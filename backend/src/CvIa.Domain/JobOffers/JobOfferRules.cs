using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Domain.JobOffers;

/// <summary>UC-050 à UC-052 : ce qu'on accepte pour lire une offre.</summary>
public static class JobOfferRules
{
    public const int MinText = 100;
    public const int MaxText = 15_000;
    public const int MaxImageBytes = 10 * 1024 * 1024;

    /// <summary>R6 : 20 offres sur les dernières 24 heures, par compte (Q1).</summary>
    public const int DailyLimit = 20;

    public static readonly TimeSpan DailyWindow = TimeSpan.FromHours(24);

    /// <summary>R2 : le texte nettoyé, entre 100 et 15 000 caractères.</summary>
    public static string CheckText(string text)
    {
        var clean = text.Trim();
        return clean.Length switch
        {
            < MinText => throw new JobOfferTextTooShort(),
            > MaxText => throw new JobOfferTextTooLong(),
            _ => clean,
        };
    }

    /// <summary>R3 : le type de l'image, lu sur son contenu (JPEG, PNG ou WebP, 10 Mo au plus), ou <see cref="JobOfferImageNotSupported"/>.</summary>
    public static string ImageType(ReadOnlySpan<byte> content)
    {
        if (content.IsEmpty || content.Length > MaxImageBytes)
        {
            throw new JobOfferImageNotSupported();
        }

        return content switch
        {
            [0xFF, 0xD8, 0xFF, ..] => "image/jpeg",
            [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, ..] => "image/png",
            [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => "image/webp",
            _ => throw new JobOfferImageNotSupported(),
        };
    }

    /// <summary>R6 : refuse la 21e offre des dernières 24 heures.</summary>
    public static void CheckDailyLimit(int offersInWindow)
    {
        if (offersInWindow >= DailyLimit)
        {
            throw new JobOfferDailyLimit();
        }
    }
}