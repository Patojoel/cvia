using System.Globalization;
using System.Text;

namespace CvIa.Domain.JobCatalog;

/// <summary>UC-119 R2 : un texte venu d'un fichier, sans caractère de contrôle ni de sens d'écriture, et borné.</summary>
public static class SourceText
{
    /// <returns><c>null</c> s'il ne reste rien.</returns>
    public static string? Clean(string? text, int maxLength)
    {
        if (text is null)
        {
            return null;
        }

        var clean = new StringBuilder();
        var needsSpace = false;
        foreach (var rune in text.EnumerateRunes())
        {
            if (Rune.IsWhiteSpace(rune))
            {
                needsSpace = clean.Length > 0;
                continue;
            }

            if (IsHidden(rune))
            {
                continue;
            }

            if (clean.Length + (needsSpace ? 1 : 0) + rune.Utf16SequenceLength > maxLength)
            {
                break;
            }

            if (needsSpace)
            {
                clean.Append(' ');
                needsSpace = false;
            }

            clean.Append(rune.ToString());
        }

        return clean.Length == 0 ? null : clean.ToString();
    }

    // Les sélecteurs de variante et les remplisseurs hangul ne se voient pas non plus, sous une autre catégorie.
    public static bool IsHidden(Rune rune) =>
        Rune.GetUnicodeCategory(rune)
            is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned
        || rune.Value is (>= 0xFE00 and <= 0xFE0F) or (>= 0xE0100 and <= 0xE01EF) or 0x115F or 0x1160 or 0x3164 or 0xFFA0;
}