using System.Text.RegularExpressions;

namespace CvIa.Domain.Cv;

/// <summary>
/// R5 du PRD : l'assistant met en forme, il n'invente rien. Ces contrôles sont faits sur toute réponse de l'assistant, quel qu'il soit :
/// un chiffre, une année, un e-mail ou un téléphone qui n'est pas dans ce qu'a donné le candidat est une invention.
/// </summary>
public static partial class CvFacts
{
    /// <summary>Vrai si <paramref name="written"/> contient un nombre absent de <paramref name="source"/>.</summary>
    public static bool AddsNumbers(string source, string written)
    {
        var known = Numbers(source).ToHashSet(StringComparer.Ordinal);
        return Numbers(written).Any(number => !known.Contains(number));
    }

    /// <summary>
    /// UC-031 : le CV composé garde tous les faits des réponses (identité, postes, dates, diplômes, compétences…) et ne prend de
    /// l'assistant que le résumé et les missions réécrits. Un texte réécrit qui ajoute un nombre, ou des missions pour un autre nombre de
    /// postes, sont ignorés : le texte du candidat reste.
    /// </summary>
    public static CvDocument KeepFacts(CvDocument answers, string summary, IReadOnlyList<IReadOnlyList<string>> missions)
    {
        var experiences = missions.Count == answers.Experiences.Count
            ? answers.Experiences.Select((experience, index) => experience with { Missions = Missions(experience.Missions, missions[index]) }).ToList()
            : answers.Experiences;
        return answers with { Summary = Text(answers.Summary, summary), Experiences = experiences };
    }

    /// <summary>
    /// UC-034 : vrai si un CV lu dans un texte contient une année, un e-mail ou un téléphone absent de ce texte. Une image ne se vérifie
    /// pas ainsi : le candidat relit l'import avant de le confirmer.
    /// </summary>
    public static bool InventsFacts(string source, CvDocument read)
    {
        var years = read.Experiences.SelectMany(e => new[] { e.Start, e.End })
            .Concat(read.Educations.Select(e => e.Year))
            .SelectMany(Years);
        var sourceYears = Years(source).ToHashSet(StringComparer.Ordinal);
        var email = read.Identity.Email.Trim();
        var phone = Digits(read.Identity.Phone);
        return years.Any(year => !sourceYears.Contains(year))
            || (email.Length > 0 && !source.Contains(email, StringComparison.OrdinalIgnoreCase))
            || (phone.Length > 0 && !Digits(source).Contains(phone, StringComparison.Ordinal));
    }

    private static string Text(string original, string rewritten)
    {
        var text = rewritten.Trim();
        return text.Length == 0 || text.Length > CvDocumentRules.LongText || AddsNumbers(original, text) ? original : text;
    }

    private static IReadOnlyList<string> Missions(IReadOnlyList<string> original, IReadOnlyList<string> rewritten)
    {
        var lines = rewritten.Select(line => line.Trim()).Where(line => line.Length > 0).ToList();
        var usable = original.Count > 0
            && lines.Count is > 0 and <= CvDocumentRules.MaxMissions
            && lines.All(line => line.Length <= CvDocumentRules.LongText)
            && !AddsNumbers(string.Join("\n", original), string.Join("\n", lines));
        return usable ? lines : original;
    }

    private static IEnumerable<string> Numbers(string text) => Number().Matches(text).Select(match => match.Value);

    private static IEnumerable<string> Years(string text) => Year().Matches(text).Select(match => match.Value);

    private static string Digits(string text) => string.Concat(text.Where(char.IsAsciiDigit));

    [GeneratedRegex("[0-9]+")]
    private static partial Regex Number();

    [GeneratedRegex("(?<![0-9])(19|20)[0-9]{2}(?![0-9])")]
    private static partial Regex Year();
}