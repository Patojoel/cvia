using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Domain.Cv;

/// <summary>UC-062 : prix, tons, bornes du texte et contrôle anti-invention de la lettre (R1).</summary>
public static partial class CoverLetterRules
{
    /// <summary>R2 : une lettre seule.</summary>
    public const int Credits = 2;

    /// <summary>R2 : demandée avec le CV adapté, la lettre ajoute 1 crédit (4 au lieu de 5).</summary>
    public const int BundleCredits = 1;

    public const int MinBody = 200;
    public const int MaxBody = 5_000;

    /// <summary>R3 : formel (par défaut), administratif, moderne. Stockés en base : un contrat.</summary>
    public static readonly IReadOnlyList<string> Tones = ["formal", "administrative", "modern"];

    public static string Tone(string tone) => Tones.Contains(tone) ? tone : throw new CoverLetterToneInvalid();

    /// <summary>Formules de politesse et titres écrits avec une majuscule au milieu d'une phrase, jamais des faits.</summary>
    private static readonly HashSet<string> CourtesyWords = new(StringComparer.Ordinal)
    {
        "madame", "monsieur", "mesdames", "messieurs", "mademoiselle", "directeur", "directrice", "president", "presidente",
        "responsable", "ressources", "humaines", "rh", "drh", "pdg", "dg", "cv", "objet", "je", "dear", "sir", "madam", "mr", "mrs",
        "ms", "yours", "i", "hiring", "manager", "human", "resources", "hr", "subject",
    };

    /// <summary>
    /// R1 : la lettre écrite par l'IA. Trop courte ou trop longue : refusée. Un nombre doit venir de <paramref name="facts"/> (le CV adapté,
    /// le titre et l'entreprise de l'offre : jamais l'expérience ou le diplôme demandés) ; un nom propre (majuscule au milieu d'une phrase)
    /// doit venir de <paramref name="facts"/> ou de <paramref name="offerNames"/> (lieu, missions, compétences de l'offre). Sinon : sortie
    /// refusée (nouvelle tentative, puis remboursement).
    /// </summary>
    public static string Check(string written, string facts, string offerNames)
    {
        var body = Clean(written);
        return body.Length is < MinBody or > MaxBody || CvFacts.AddsNumbers(facts, body) || AddsNames(facts + "\n" + offerNames, body)
            ? throw new AiOutputRejected()
            : body;
    }

    /// <summary>Un mot à majuscule qui ne commence pas une phrase, absent des sources (casse et accents ignorés).</summary>
    public static bool AddsNames(string sources, string written)
    {
        var known = Word().Matches(sources).Select(match => Plain(match.Value)).ToHashSet(StringComparer.Ordinal);
        foreach (Match match in Word().Matches(written))
        {
            if (!char.IsUpper(match.Value[0]) || StartsSentence(written, match.Index))
            {
                continue;
            }

            var word = Plain(match.Value);
            if (!known.Contains(word) && !CourtesyWords.Contains(word))
            {
                return true;
            }
        }

        return false;
    }

    private static bool StartsSentence(string text, int index)
    {
        var i = index - 1;
        while (i >= 0 && text[i] is ' ' or '\t' or '«' or '"' or '(' or '\'')
        {
            i--;
        }

        return i < 0 || text[i] is '.' or '!' or '?' or ':' or '\n';
    }

    private static string Plain(string word)
    {
        var plain = new StringBuilder();
        foreach (var c in word.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                plain.Append(char.ToLowerInvariant(c));
            }
        }

        return plain.ToString();
    }

    [GeneratedRegex(@"\p{L}[\p{L}\p{Mn}]*")]
    private static partial Regex Word();

    /// <summary>R6 : un texte retouché à la main, 1 à 5 000 caractères.</summary>
    public static string Edited(string written)
    {
        var body = Clean(written);
        return body.Length is 0 or > MaxBody ? throw new CoverLetterBodyInvalid() : body;
    }

    /// <summary>Fins de ligne unifiées, espaces du bord retirés, trois sauts de ligne ou plus ramenés à deux (un paragraphe).</summary>
    private static string Clean(string text)
    {
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').Select(line => line.TrimEnd());
        var joined = string.Join('\n', lines).Trim();
        while (joined.Contains("\n\n\n", StringComparison.Ordinal))
        {
            joined = joined.Replace("\n\n\n", "\n\n", StringComparison.Ordinal);
        }

        return joined;
    }
}