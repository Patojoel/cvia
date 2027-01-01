using CvIa.Application.Ai.Ports;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.Ai;
using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Ai.Calls;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary>
/// Le lecteur de Development et Test : déterministe, sans réseau. La première ligne est le poste ; « Entreprise : », « Lieu : »,
/// « Contrat : », « Salaire : », « Publié », « Date limite : » remplissent leur champ ; une ligne qui commence par un tiret est une mission.
/// </summary>
internal sealed class ScriptedPostingAssistant(IAiCallLog calls, IActivePrompts prompts) : IPostingAssistant
{
    private static readonly string[] OfferWords = ["poste", "recrut", "emploi", "stage", "offre", "job", "hiring", "position", "vacancy"];

    public Task<PostingAnswer> Read(string pageText, CancellationToken cancellationToken) =>
        ScriptedCalls.Report(
            calls, prompts, AiActions.PostingRead, PromptFamily.PostingReader, () => Task.FromResult(Parse(pageText)), cancellationToken);

    // Un titre dont un mot est le nom français ou anglais d'un métier reçoit son code.
    public Task<IReadOnlyList<IReadOnlyList<string>>> Classify(
        IReadOnlyList<string> titles, IReadOnlyList<Trade> trades, CancellationToken cancellationToken) =>
        ScriptedCalls.Report(
            calls, prompts, AiActions.TradeClassify, PromptFamily.PostingReader,
            () => Task.FromResult<IReadOnlyList<IReadOnlyList<string>>>(
                [.. titles.Select(title => (IReadOnlyList<string>)
                    [.. trades.Where(trade => Named(title, trade.NameFr) || Named(title, trade.NameEn)).Select(trade => trade.Code).Take(3)])]),
            cancellationToken);

    private static bool Named(string title, string name) =>
        CatalogWords.Of(title) is var words && CatalogWords.Of(name) is [var first, ..] && words.Contains(first);

    private static PostingAnswer Parse(string text)
    {
        var lines = text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        string? Field(params string[] labels) => lines
            .SelectMany(line => labels.Where(label => line.StartsWith(label, StringComparison.OrdinalIgnoreCase))
                .Select(label => line[label.Length..].TrimStart(' ', ':').Trim()))
            .FirstOrDefault();

        return new PostingAnswer(
            OfferWords.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase)),
            AsksMoney: false,
            new PostingDraft(
                lines.FirstOrDefault(),
                Field("Entreprise", "Company"),
                Field("Lieu", "Location"),
                Field("Contrat")?.ToLowerInvariant(),
                Field("Salaire", "Salary"),
                lines.FirstOrDefault(line => line.StartsWith("Publié", StringComparison.OrdinalIgnoreCase)),
                Field("Date limite", "Deadline"),
                Missions: [.. lines.Where(line => line.StartsWith('-')).Select(line => line.TrimStart('-', ' '))],
                Language: "fr"));
    }
}