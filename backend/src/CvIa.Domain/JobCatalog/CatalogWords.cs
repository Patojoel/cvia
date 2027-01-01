using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CvIa.Domain.JobCatalog;

/// <summary>
/// La seule façon de normaliser un nom de métier, un titre, une recherche ou un champ d'empreinte : minuscules, sans accents ni
/// apostrophes, « œ » écrit « oe », pluriel simple ôté des mots de 4 lettres et plus, « C++ » et « C# » gardés.
/// </summary>
public static partial class CatalogWords
{
    private const int PluralFrom = 4;

    public static IReadOnlyList<string> Of(string? text)
    {
        // Les caractères cachés sont ôtés avant tout : ils coupent un mot sans se voir, et certains font échouer la décomposition.
        var seen = new StringBuilder();
        foreach (var rune in (text ?? "").EnumerateRunes())
        {
            if (Rune.IsWhiteSpace(rune))
            {
                seen.Append(' ');
            }
            else if (rune != Rune.ReplacementChar && !SourceText.IsHidden(rune))
            {
                seen.Append(rune.ToString());
            }
        }

        var words = new List<string>();
        var word = new StringBuilder();
        foreach (var rune in seen.ToString().Normalize(NormalizationForm.FormD).EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var lower = Rune.ToLowerInvariant(rune);
            if (lower.Value is 'œ' or 'æ')
            {
                word.Append(lower.Value == 'œ' ? "oe" : "ae");
            }
            else if (Rune.IsLetterOrDigit(lower) || (word.Length > 0 && lower.Value is '+' or '#'))
            {
                word.Append(lower.ToString());
            }
            else
            {
                Flush();
            }
        }

        Flush();
        return words;

        void Flush()
        {
            if (word.Length >= PluralFrom && word[^1] is 's' or 'x')
            {
                word.Length--;
            }

            if (word.Length > 0)
            {
                words.Add(word.ToString());
                word.Clear();
            }
        }
    }

    /// <summary>Les mots d'un titre, sans « H/F » ni « (e) ».</summary>
    public static IReadOnlyList<string> OfTitle(string? title) => Of(WithoutGender(title));

    internal static string WithoutGender(string? title) => GenderMarks().Replace(title ?? "", " ");

    // « H/F », « (F/H/X) », « (e) », « (trice) », « ·euse ».
    [GeneratedRegex(
        @"\(?\b[hfmw]\s*/\s*[hfmw](\s*/\s*[xdh])?\b\)?|(?<=\p{L})(\((e|ne|se|euse|trice|rice|ère)s?\)|[·•](e|ne|se|euse|trice|rice)s?\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex GenderMarks();
}