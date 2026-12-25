using System.Buffers.Binary;
using System.Text;

using CvIa.Domain.Cv.Errors;
using CvIa.Infrastructure.Cv;
using CvIa.Infrastructure.Shared.Images;

using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CvIa.IntegrationTests.Infrastructure.Shared;

/// <summary>
/// UC-040, UC-101 : une image reçue est refaite sans rien de l'original, et un fichier qui ment sur sa taille n'est jamais décodé.
/// </summary>
public sealed class ImageRedrawerTests : IDisposable
{
    private readonly RenderingLimit _limit = new();

    public void Dispose() => _limit.Dispose();

    [Fact]
    public void A_plain_image_says_its_size()
    {
        Assert.Equal((400, 300), ImageDimensions.Read(Picture(ImageFormat.Jpeg)));
        Assert.Equal((400, 300), ImageDimensions.Read(Picture(ImageFormat.Png)));
        Assert.Equal((400, 300), ImageDimensions.Read(Picture(ImageFormat.Webp)));
    }

    [Fact]
    public void A_png_that_hides_its_size_behind_another_chunk_is_not_read()
    {
        // Le premier morceau, inconnu, annonce 100 x 100 ; le vrai en-tête, derrière, 12 000 x 12 000.
        byte[] liar = [.. PngSignature, .. Chunk("teSt", 100, 100), .. Chunk("IHDR", 12_000, 12_000), .. new byte[64]];

        Assert.Null(ImageDimensions.Read(liar));
    }

    [Theory]
    [InlineData(0x01)]
    [InlineData(0xD0)]
    [InlineData(0xD8)]
    [InlineData(0x02)]
    [InlineData(0xFF)]
    public void A_jpeg_with_a_marker_without_length_is_not_read(byte marker)
    {
        // Un marqueur sans longueur décale une lecture naïve jusqu'à la fausse taille cachée dans le commentaire.
        var picture = Picture(ImageFormat.Jpeg);
        byte[] liar = [0xFF, 0xD8, 0xFF, marker, .. Comment([.. new byte[200], .. FrameHeader(100, 100), .. new byte[50]]), .. picture[2..]];

        Assert.Null(ImageDimensions.Read(liar));
    }

    [Fact]
    public async Task A_jpeg_keeps_nothing_of_the_original_file()
    {
        byte[] sent = [.. Picture(ImageFormat.Jpeg), .. Encoding.ASCII.GetBytes("GPS=4.05,9.70")];

        var photo = await Photos().ToJpeg(sent, TestContext.Current.CancellationToken);

        Assert.Equal((400, 300), ImageDimensions.Read(photo));
        Assert.DoesNotContain("GPS", Encoding.Latin1.GetString(photo), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_photo_turned_by_the_phone_comes_back_upright()
    {
        var sent = Turned(Picture(ImageFormat.Jpeg), orientation: 6);
        Assert.Equal((300, 400), ImageDimensions.Read(sent));

        var photo = await Photos().ToJpeg(sent, TestContext.Current.CancellationToken);

        Assert.Equal((300, 400), ImageDimensions.Read(photo));
        Assert.DoesNotContain("Exif", Encoding.Latin1.GetString(photo), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_big_photo_is_reduced_and_too_many_pixels_are_refused()
    {
        var photo = await Photos().ToJpeg(Picture(ImageFormat.Jpeg, 3_000, 2_000), TestContext.Current.CancellationToken);
        Assert.Equal((1_200, 800), ImageDimensions.Read(photo));

        byte[] huge = [.. PngSignature, .. Chunk("IHDR", 16_000, 16_000), .. new byte[64]];
        await Assert.ThrowsAsync<PhotoNotSupported>(() => Photos().ToJpeg(huge, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_few_drawings_run_at_the_same_time_and_the_others_wait()
    {
        var (running, most, gate) = (0, 0, new object());
        await Parallel.ForEachAsync(Enumerable.Range(0, 12), TestContext.Current.CancellationToken, async (_, ct) => await _limit.Run(
            () =>
            {
                lock (gate)
                {
                    most = Math.Max(most, ++running);
                }

                Thread.Sleep(5);
                lock (gate)
                {
                    running--;
                }

                return true;
            },
            ct));

        Assert.InRange(most, 1, 3);
    }

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private CvPhotoImages Photos() => new(new ImageRedrawer(_limit));

    private static byte[] Picture(ImageFormat format, float width = 400, float height = 300)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        return Document.Create(document => document.Page(page =>
            {
                page.Size(width, height, Unit.Point);
                page.Content().Background(Colors.Blue.Medium).Text("Awa");
            }))
            .GenerateImages(new ImageGenerationSettings { ImageFormat = format, RasterDpi = 72 })
            .First();
    }

    /// <summary>Le même fichier avec un bloc Exif qui dit de le tourner, comme un téléphone tenu debout.</summary>
    private static byte[] Turned(byte[] jpeg, byte orientation)
    {
        byte[] exif =
        [
            0x45, 0x78, 0x69, 0x66, 0, 0, 0x49, 0x49, 0x2A, 0, 8, 0, 0, 0, 1, 0,
            0x12, 0x01, 3, 0, 1, 0, 0, 0, orientation, 0, 0, 0, 0, 0, 0, 0,
        ];
        return [0xFF, 0xD8, 0xFF, 0xE1, 0, (byte)(exif.Length + 2), .. exif, .. jpeg[2..]];
    }

    private static byte[] Chunk(string type, uint width, uint height)
    {
        var chunk = new byte[25];
        BinaryPrimitives.WriteUInt32BigEndian(chunk, 13);
        Encoding.ASCII.GetBytes(type).CopyTo(chunk, 4);
        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(8), width);
        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(12), height);
        (chunk[16], chunk[17]) = (8, 2);
        return chunk;
    }

    private static byte[] Comment(byte[] text)
    {
        var segment = new byte[text.Length + 4];
        (segment[0], segment[1]) = (0xFF, 0xFE);
        BinaryPrimitives.WriteUInt16BigEndian(segment.AsSpan(2), (ushort)(text.Length + 2));
        text.CopyTo(segment, 4);
        return segment;
    }

    private static byte[] FrameHeader(ushort width, ushort height) =>
        [0xFF, 0xC0, 0, 11, 8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 1, 1, 0x11, 0];
}