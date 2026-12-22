using CvIa.Domain.Cv.Errors;

namespace CvIa.Domain.Cv;

/// <summary>
/// Le type d'un fichier reçu, lu sur ses premiers octets et jamais sur son nom ou l'en-tête du client (UC-034 R8, UC-033).
/// </summary>
public static class CvFiles
{
    public const int MaxDocumentBytes = 10 * 1024 * 1024;
    public const int MaxAudioBytes = 3 * 1024 * 1024;
    public const int MaxPhotoBytes = 2 * 1024 * 1024;

    public const string Pdf = "application/pdf";
    public const string Docx = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";
    public const string Webp = "image/webp";

    /// <summary>Le type d'un CV importé : PDF, Word (.docx, archive ZIP) ou image ; autre chose, vide ou trop gros : <see cref="CvFileNotSupported"/>.</summary>
    public static string DocumentType(ReadOnlySpan<byte> content)
    {
        if (content.IsEmpty || content.Length > MaxDocumentBytes)
        {
            throw new CvFileNotSupported();
        }

        return content switch
        {
            [0x25, 0x50, 0x44, 0x46, ..] => Pdf,
            [0x50, 0x4B, 0x03, 0x04, ..] => Docx,
            [0xFF, 0xD8, 0xFF, ..] => Jpeg,
            [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, ..] => Png,
            [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => Webp,
            _ => throw new CvFileNotSupported(),
        };
    }

    /// <summary>Le type d'un enregistrement vocal : WebM, Ogg, MP4 (m4a), WAV ou MP3 ; autre chose, vide ou trop gros : <see cref="AudioNotSupported"/>.</summary>
    public static string AudioType(ReadOnlySpan<byte> content)
    {
        if (content.IsEmpty || content.Length > MaxAudioBytes)
        {
            throw new AudioNotSupported();
        }

        return content switch
        {
            [0x1A, 0x45, 0xDF, 0xA3, ..] => "audio/webm",
            [0x4F, 0x67, 0x67, 0x53, ..] => "audio/ogg",
            [_, _, _, _, 0x66, 0x74, 0x79, 0x70, ..] => "audio/mp4",
            [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x41, 0x56, 0x45, ..] => "audio/wav",
            [0x49, 0x44, 0x33, ..] => "audio/mpeg",
            [0xFF, var second, ..] when (second & 0xE0) == 0xE0 => "audio/mpeg",
            _ => throw new AudioNotSupported(),
        };
    }

    /// <summary>UC-040 R1 : le type d'une photo, JPEG, PNG ou WebP ; autre chose, vide ou trop gros : <see cref="PhotoNotSupported"/>.</summary>
    public static string PhotoType(ReadOnlySpan<byte> content)
    {
        if (content.IsEmpty || content.Length > MaxPhotoBytes)
        {
            throw new PhotoNotSupported();
        }

        return content switch
        {
            [0xFF, 0xD8, 0xFF, ..] => Jpeg,
            [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, ..] => Png,
            [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => Webp,
            _ => throw new PhotoNotSupported(),
        };
    }

    public static bool IsImage(string contentType) => contentType is Jpeg or Png or Webp;
}