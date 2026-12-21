using CvIa.Domain.Identity.Errors;

namespace CvIa.Domain.Identity;

/// <summary>Une adresse e-mail normalisée : sans espaces autour, en minuscules, 254 caractères au plus (UC-008 A2).</summary>
public static class EmailAddress
{
    public const int MaxLength = 254;

    /// <summary>Renvoie l'adresse normalisée, ou lève <see cref="EmailInvalid"/> si elle est mal formée.</summary>
    public static string Normalize(string? raw)
    {
        var address = (raw ?? "").Trim().ToLowerInvariant();
        var at = address.IndexOf('@', StringComparison.Ordinal);
        var isWellFormed = address.Length is > 0 and <= MaxLength
            && at > 0
            && at == address.LastIndexOf('@')
            && at < address.Length - 1
            && !address.Any(IsForbidden);
        return isWellFormed ? address : throw new EmailInvalid();
    }

    /// <summary>
    /// Espaces, caractères de contrôle (un <c>\0</c> fait échouer PostgreSQL) et de format, dont les marques de direction
    /// (<c>U+202E</c> afficherait une adresse trompeuse).
    /// </summary>
    private static bool IsForbidden(char c) =>
        char.IsWhiteSpace(c)
        || char.IsControl(c)
        || char.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.Format
            or System.Globalization.UnicodeCategory.LineSeparator
            or System.Globalization.UnicodeCategory.ParagraphSeparator;
}