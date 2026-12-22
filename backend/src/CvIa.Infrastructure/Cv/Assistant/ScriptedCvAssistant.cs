using System.Globalization;
using System.Text.RegularExpressions;

using CvIa.Application.Cv.Ports;
using CvIa.Domain.Cv;

namespace CvIa.Infrastructure.Cv.Assistant;

/// <summary>
/// L'assistant de Development et Test : déterministe, sans réseau, et qui n'ajoute jamais rien (R5). Il découpe, met des majuscules
/// et des points ; il range un texte importé ligne par ligne. Jamais branché en production (<c>Ai:EnableScriptedAssistant</c>).
/// </summary>
internal sealed partial class ScriptedCvAssistant : ICvAssistant
{
    public Task<IReadOnlyList<string>> Rewrite(string text, RewriteKind kind, string language, CancellationToken cancellationToken)
    {
        var sentences = Sentences(text);
        IReadOnlyList<string> lines = kind == RewriteKind.Summary ? [string.Join(" ", sentences)] : sentences;
        return Task.FromResult(lines);
    }

    public Task<string> Transcribe(byte[] audio, string contentType, string language, CancellationToken cancellationToken) =>
        Task.FromResult(language == "en"
            ? "I hold a bachelor's degree in accounting from the University of Douala, 2021."
            : "J'ai une licence en comptabilité de l'Université de Douala, obtenue en 2021.");

    public Task<CvDocument> Read(CvSource source, CancellationToken cancellationToken)
    {
        var lines = (source.Text ?? "")
            .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(line => Clip(line, CvDocumentRules.ShortText))
            .ToList();
        var email = lines.FirstOrDefault(line => line.Contains('@', StringComparison.Ordinal)) ?? "";
        var phone = lines.FirstOrDefault(line => line.Count(char.IsDigit) >= 9 && !line.Contains('@', StringComparison.Ordinal)) ?? "";
        var rest = lines.Skip(2).Where(line => line != email && line != phone);
        var document = CvDocument.Empty with
        {
            Identity = new CvIdentity(lines.ElementAtOrDefault(0) ?? "", lines.ElementAtOrDefault(1) ?? "", "", phone, email),
            Summary = Clip(string.Join(" ", rest), CvDocumentRules.LongText),
        };
        return Task.FromResult(document);
    }

    public Task<CvDocument> Compose(CvDocument answers, CancellationToken cancellationToken)
    {
        var document = answers with
        {
            Summary = string.Join(" ", Sentences(answers.Summary)),
            Experiences = answers.Experiences
                .Select(e => e with { Missions = e.Missions.SelectMany(Sentences).Take(CvDocumentRules.MaxMissions).ToList() })
                .ToList(),
        };
        return Task.FromResult(document);
    }

    /// <summary>
    /// UC-047 : deux variantes sans rien ajouter. La première met en forme (phrases, majuscules, compétences triées), la seconde inverse
    /// l'ordre des phrases et des éléments.
    /// </summary>
    public Task<IReadOnlyList<CvDocument>> Improve(CvDocument cv, CvImproveRequest request, CancellationToken cancellationToken)
    {
        CvDocument Variant(bool reversed)
        {
            IEnumerable<string> Order(IEnumerable<string> items) => reversed ? items.Reverse() : items.Order(StringComparer.Ordinal);
            string Text(string text) => string.Join(" ", reversed ? Enumerable.Reverse(Sentences(text)) : Sentences(text));
            return cv with
            {
                Identity = cv.Identity with { Headline = Capitalize(cv.Identity.Headline.Trim()) },
                Summary = Text(cv.Summary),
                Skills = Order(cv.Skills.Where(s => s.Trim().Length > 0).Select(s => Capitalize(s.Trim()))).ToList(),
                Projects = cv.Projects.Select(p => p with { Description = Text(p.Description) }).ToList(),
                Volunteering = cv.Volunteering.Select(v => v with { Description = Text(v.Description) }).ToList(),
                Interests = Order(cv.Interests.Where(i => i.Trim().Length > 0).Select(i => Capitalize(i.Trim()))).ToList(),
            };
        }

        IReadOnlyList<CvDocument> variants = [Variant(reversed: false), Variant(reversed: true)];
        return Task.FromResult(variants);
    }

    private static List<string> Sentences(string text) =>
        SentenceBreak().Split(text ?? "")
            .Select(part => part.Trim())
            .Where(part => part.Length > 0)
            .Select(part => Clip(Capitalize(part), CvDocumentRules.LongText - 1).TrimEnd('.') + ".")
            .ToList();

    private static string Capitalize(string text) =>
        text.Length == 0 ? text : char.ToUpper(text[0], CultureInfo.InvariantCulture) + text[1..];

    private static string Clip(string text, int max) => text.Length <= max ? text : text[..max];

    [GeneratedRegex(@"[.;\n]+|\s+et\s+|\s+and\s+")]
    private static partial Regex SentenceBreak();
}