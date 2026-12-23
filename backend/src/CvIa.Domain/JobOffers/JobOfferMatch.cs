using System.Globalization;
using System.Text;

namespace CvIa.Domain.JobOffers;

/// <summary>
/// UC-054 : le score de correspondance, gratuit et sans IA. Chaque compétence de la fiche est cherchée dans tout le texte du CV (mots
/// normalisés : casse, accents, pluriels simples) : présente si tous ses mots y sont. Score : 80 points pour la part des compétences
/// présentes, 20 pour l'intitulé du poste retrouvé dans le CV. Sans compétence listée, l'intitulé compte seul.
/// </summary>
public static class JobOfferMatch
{
    private const int SkillsWeight = 80;
    private const int TitleWeight = 20;

    private static readonly HashSet<string> StopWords =
        ["de", "du", "des", "la", "le", "les", "et", "en", "un", "une", "a", "of", "the", "and", "in", "to", "for", "with", "h", "f"];

    public static JobOfferMatchResult Compute(JobOfferSheet sheet, string cvText)
    {
        var words = Words(cvText).ToHashSet();
        var present = new List<string>();
        var missing = new List<string>();
        foreach (var skill in sheet.Skills)
        {
            var skillWords = Words(skill).ToList();
            (skillWords.Count > 0 && skillWords.All(words.Contains) ? present : missing).Add(skill);
        }

        var titleWords = Words(sheet.Title).ToList();
        var title = titleWords.Count == 0 ? 0 : (double)titleWords.Count(words.Contains) / titleWords.Count;
        var score = sheet.Skills.Count == 0
            ? (int)Math.Round(title * 100)
            : (int)Math.Round((SkillsWeight * present.Count / (double)sheet.Skills.Count) + (TitleWeight * title));
        return new JobOfferMatchResult(Math.Clamp(score, 0, 100), present, missing);
    }

    /// <summary>Les mots utiles d'un texte : minuscules, sans accents, sans mots vides, pluriel simple retiré.</summary>
    public static IEnumerable<string> Words(string text)
    {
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
}

/// <summary>Le score sur 100, les compétences de l'offre présentes dans le CV et celles qui manquent.</summary>
public sealed record JobOfferMatchResult(int Score, IReadOnlyList<string> Present, IReadOnlyList<string> Missing);