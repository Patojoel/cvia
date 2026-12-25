using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CvIa.Infrastructure.Shared.Images;

/// <summary>
/// Refait une image reçue : elle est dessinée sur une page à sa taille, puis cette page est enregistrée. Rien du fichier d'origine ne
/// reste : ni lieu, ni appareil, ni données ajoutées à la fin. Une image tournée par son téléphone revient à l'endroit.
/// </summary>
internal sealed class ImageRedrawer(RenderingLimit limit)
{
    /// <summary>Une photo de téléphone en fait 12 millions ; au-delà, le décodage prendrait trop de mémoire.</summary>
    private const long MaxPixels = 16_000_000;

    static ImageRedrawer() => QuestPDF.Settings.License = LicenseType.Community;

    /// <summary>L'image refaite, de <paramref name="maxSide"/> pixels au plus ; <c>null</c> si le fichier n'est pas une image lisible.</summary>
    public async Task<byte[]?> Redraw(byte[] content, int maxSide, ImageFormat format, CancellationToken cancellationToken) =>
        ImageDimensions.Read(content) is { } size && (long)size.Width * size.Height <= MaxPixels
            ? await limit.Run(() => Draw(content, size, maxSide, format), cancellationToken)
            : null;

    private static byte[]? Draw(byte[] content, (int Width, int Height) size, int maxSide, ImageFormat format)
    {
        var scale = Math.Min(1f, maxSide / (float)Math.Max(size.Width, size.Height));
        var (width, height) = (Math.Max(1f, size.Width * scale), Math.Max(1f, size.Height * scale));
        try
        {
            // À 72 points par pouce, un point de la page est un pixel de l'image.
            return Document.Create(document => document.Page(page =>
                {
                    page.Size(width, height, Unit.Point);
                    page.Margin(0);
                    page.PageColor(Colors.White);
                    page.Content().AlignCenter().AlignMiddle().Image(content).FitArea();
                }))
                .GenerateImages(new ImageGenerationSettings { ImageFormat = format, ImageCompressionQuality = ImageCompressionQuality.High, RasterDpi = 72 })
                .First();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            // Un fichier abîmé, ou qui n'a de l'image que les premiers octets.
            return null;
        }
    }
}