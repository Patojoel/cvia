using System.Globalization;
using System.Text;

namespace CvIa.Domain.Cv;

/// <summary>Les mots utiles d'un texte, pour savoir si deux textes parlent de la même chose : casse, accents, pluriels et petits mots ignorés.</summary>
public static class CvWords
{
    private static readonly HashSet<string> StopWords =
        ["de", "du", "des", "la", "le", "les", "et", "en", "un", "une", "a", "au", "aux", "d", "l", "pour", "avec", "sur", "of", "the", "and", "in", "to", "for", "with", "h", "f"];

    /// <summary>Les verbes passe-partout : « Effectuer les rapprochements » se retrouve dans « Rapprochements mensuels ».</summary>
    private static readonly HashSet<string> EmptyVerbs =
        ["effectuer", "faire", "realiser", "assurer", "gerer", "prescrit", "perform", "make", "ensure", "handle", "manage", "carry", "out"];

    /// <summary>Les mots utiles : minuscules, sans accents, sans mots vides, pluriel simple retiré.</summary>
    public static IEnumerable<string> Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var plain = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            plain.Append(char.IsLetterOrDigit(c) || c is '+' or '#' ? char.ToLowerInvariant(c) : ' ');
        }

        return plain.ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => !StopWords.Contains(word))
            .Select(word => word.Length > 3 && word.EndsWith('s') ? word[..^1] : word);
    }

    /// <summary>Le texte reprend au moins 7 mots utiles sur 10 du libellé, à la terminaison près (« Saisir » et « Saisie »).</summary>
    public static bool Says(string text, string label)
    {
        var wanted = Of(label).Where(word => !EmptyVerbs.Contains(word)).ToList();
        var words = Of(text).ToList();
        return wanted.Count > 0 && wanted.Count(word => words.Exists(other => IsSame(word, other))) * 10 >= wanted.Count * 7;
    }

    /// <summary>Tout le texte du CV où une compétence peut apparaître.</summary>
    public static string TextOf(CvDocument cv)
    {
        ArgumentNullException.ThrowIfNull(cv);
        return string.Join('\n', CvLines.Of(cv).Select(line => line.Text)
            .Append(cv.Identity.Headline)
            .Concat(cv.Projects.Select(project => project.Name)));
    }

    private static bool IsSame(string word, string other)
    {
        var shortest = Math.Min(word.Length, other.Length);
        var stem = Math.Max(3, shortest - 2);
        return word == other || (shortest >= 4 && string.CompareOrdinal(word, 0, other, 0, stem) == 0);
    }
}