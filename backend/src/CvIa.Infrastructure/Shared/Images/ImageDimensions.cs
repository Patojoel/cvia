using System.Buffers.Binary;

namespace CvIa.Infrastructure.Shared.Images;

/// <summary>
/// La taille annoncée par une image JPEG, PNG ou WebP, lue sans la décoder : un petit fichier peut annoncer une image énorme et vider la
/// mémoire du serveur au décodage. La lecture doit voir la même taille que le décodeur : au moindre doute sur la structure, pas de taille.
/// </summary>
internal static class ImageDimensions
{
    public static (int Width, int Height)? Read(ReadOnlySpan<byte> image) => image switch
    {
        [0x89, 0x50, 0x4E, 0x47, ..] => Png(image),
        [0xFF, 0xD8, 0xFF, ..] => Jpeg(image),
        [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => WebP(image),
        _ => null,
    };

    // Le premier morceau doit être l'en-tête (IHDR, 13 octets) : un autre morceau placé devant annoncerait une fausse taille.
    private static (int, int)? Png(ReadOnlySpan<byte> image) => image.Length < 33 || image[8..16] is not [0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52]
        ? null
        : Valid(BinaryPrimitives.ReadUInt32BigEndian(image[16..]), BinaryPrimitives.ReadUInt32BigEndian(image[20..]));

    // Les segments jusqu'au début d'image (SOF). Seuls les segments ordinaires, qui portent leur longueur, peuvent le précéder : un marqueur
    // sans longueur décalerait la lecture jusqu'à une fausse taille cachée dans un commentaire.
    private static (int, int)? Jpeg(ReadOnlySpan<byte> image)
    {
        var (i, isTurned) = (2, false);
        while (i + 9 < image.Length && image[i] == 0xFF)
        {
            var marker = image[i + 1];
            var length = BinaryPrimitives.ReadUInt16BigEndian(image[(i + 2)..]);
            if (marker is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
            {
                var (height, width) = (BinaryPrimitives.ReadUInt16BigEndian(image[(i + 5)..]), BinaryPrimitives.ReadUInt16BigEndian(image[(i + 7)..]));
                return isTurned ? Valid(height, width) : Valid(width, height);
            }

            if (marker is not ((>= 0xE0 and <= 0xEF) or 0xDB or 0xC4 or 0xDD or 0xFE) || length < 2 || i + 2 + length > image.Length)
            {
                return null;
            }

            isTurned = isTurned || (marker == 0xE1 && IsTurned(image.Slice(i + 4, length - 2)));
            i += 2 + length;
        }

        return null;
    }

    // Les données Exif d'un téléphone : une orientation de 5 à 8 veut dire que la largeur et la hauteur s'échangent à l'affichage.
    private static bool IsTurned(ReadOnlySpan<byte> segment)
    {
        if (segment is not [0x45, 0x78, 0x69, 0x66, 0, 0, ..] || segment.Length < 16)
        {
            return false;
        }

        var tiff = segment[6..];
        var isLittle = tiff[0] == 0x49;
        var directory = isLittle ? BinaryPrimitives.ReadUInt32LittleEndian(tiff[4..]) : BinaryPrimitives.ReadUInt32BigEndian(tiff[4..]);
        if (directory + 2 > tiff.Length)
        {
            return false;
        }

        var count = Number(tiff[(int)directory..], isLittle);
        for (var entry = (int)directory + 2; count > 0 && entry + 12 <= tiff.Length; entry += 12, count--)
        {
            if (Number(tiff[entry..], isLittle) == 0x0112)
            {
                return Number(tiff[(entry + 8)..], isLittle) is >= 5 and <= 8;
            }
        }

        return false;
    }

    private static ushort Number(ReadOnlySpan<byte> bytes, bool isLittle) =>
        isLittle ? BinaryPrimitives.ReadUInt16LittleEndian(bytes) : BinaryPrimitives.ReadUInt16BigEndian(bytes);

    private static (int, int)? WebP(ReadOnlySpan<byte> image)
    {
        if (image.Length < 30)
        {
            return null;
        }

        var data = image[20..];
        return image[12..16] switch
        {
            [0x56, 0x50, 0x38, 0x58] => Valid(1u + UInt24(data[4..]), 1u + UInt24(data[7..])),
            [0x56, 0x50, 0x38, 0x4C] => Lossless(BinaryPrimitives.ReadUInt32LittleEndian(data[1..])),
            [0x56, 0x50, 0x38, 0x20] => Valid(
                BinaryPrimitives.ReadUInt16LittleEndian(data[6..]) & 0x3FFFu, BinaryPrimitives.ReadUInt16LittleEndian(data[8..]) & 0x3FFFu),
            _ => null,
        };
    }

    private static (int, int)? Lossless(uint bits) => Valid(1 + (bits & 0x3FFF), 1 + ((bits >> 14) & 0x3FFF));

    private static uint UInt24(ReadOnlySpan<byte> bytes) => bytes[0] | ((uint)bytes[1] << 8) | ((uint)bytes[2] << 16);

    private static (int, int)? Valid(uint width, uint height) => width is 0 or > 100_000 || height is 0 or > 100_000 ? null : ((int)width, (int)height);
}