using CvIa.Application.JobCatalog.Commands.LearnTrades;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobCatalog.Night;

/// <summary>
/// UC-121 R2, phase 3 : ce qu'aucun nom connu ne range part à l'IA, 50 noms par appel. D'abord les métiers que deux comptes au
/// moins cherchent sans résultat (UC-122 R5), deux appels au plus ; puis les titres des annonces des trois dernières nuits : un titre sans métier n'est
/// pas redemandé sans fin. Un appel ne mêle jamais deux sources, et une source n'en a que deux : ses titres ne faussent pas ceux du
/// voisin et ne lui prennent pas sa place. Tous ces textes sont non fiables, et encadrés comme tels.
/// </summary>
public sealed class NightTrades(
    INightWork work, ITradeNames tradeNames, IEmptySearchJobs searched, IPostingAssistant assistant, ICommandDispatcher commands)
{
    private const int TitlesPerCall = 50;
    private const int CallsPerSource = 2;
    private const int Page = 500;
    private const int Nights = 3;

    // De quoi garder 100 noms après avoir écarté ceux qu'on connaît ou qui ne sont pas des mots.
    private const int SearchedRead = 500;

    public async Task Run(NightRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        var trades = await work.Trades(cancellationToken);
        if (trades.Count == 0)
        {
            return;
        }

        var codes = trades.Select(trade => trade.Code).ToHashSet(StringComparer.Ordinal);
        await Searched(run, trades, codes, cancellationToken);
        Dictionary<string, List<Guid>> unknown = new(StringComparer.Ordinal);
        Dictionary<Guid, List<string>> bySource = [];
        await SortKnown(run, unknown, bySource, cancellationToken);
        // Un premier appel pour chacune, puis un second ; au hasard, pour que ce ne soit pas toujours la même qui attende.
        var sources = bySource.Values.ToArray();
        Random.Shared.Shuffle(sources);
        for (var call = 0; call < CallsPerSource; call++)
        {
            foreach (var titles in sources.Select(all => all.Skip(call * TitlesPerCall).Take(TitlesPerCall).ToArray()))
            {
                if (!await Ask(run, titles, trades, codes, unknown, cancellationToken))
                {
                    return;
                }
            }
        }
    }

    // Un appel raté ici n'empêche pas de ranger les titres : la réserve de la nuit s'arrête seule après trois pannes.
    private async Task Searched(NightRun run, IReadOnlyList<Trade> trades, HashSet<string> codes, CancellationToken cancellationToken)
    {
        var jobs = await searched.Since(run.Night.AddDays(-1), SearchedRead, cancellationToken);
        List<string> heads = [.. jobs.Select(EmptySearch.NameToLearn).OfType<string>().Distinct()];
        var familiar = await tradeNames.Find([.. heads.SelectMany(TradeFinder.Keys).Distinct()], cancellationToken);
        var unseen = heads.Where(head => TradeFinder.Find(head, familiar).Count == 0).Take(EmptySearch.MaxNamesPerNight).ToList();
        foreach (var names in unseen.Chunk(TitlesPerCall))
        {
            if (!await Ask(run, names, trades, codes, names.ToDictionary(name => name, _ => new List<Guid>()), cancellationToken))
            {
                return;
            }
        }
    }

    private async Task SortKnown(
        NightRun run, Dictionary<string, List<Guid>> unknown, Dictionary<Guid, List<string>> bySource, CancellationToken cancellationToken)
    {
        var after = Guid.Empty;
        while (true)
        {
            var postings = await work.UntradedPostings(run.Night.AddDays(1 - Nights), after, Page, cancellationToken);
            if (postings.Count == 0)
            {
                break;
            }

            after = postings[^1].Id;
            var names = await tradeNames.Find(
                [.. postings.SelectMany(posting => TradeFinder.Keys(posting.Title)).Distinct()], cancellationToken);
            Dictionary<Guid, IReadOnlyList<string>> found = [];
            foreach (var posting in postings)
            {
                if (TradeFinder.Find(posting.Title, names) is { Count: > 0 } known)
                {
                    found[posting.Id] = known;
                }
                else if (TradeFinder.Keys(posting.Title) is [var head, ..])
                {
                    if (unknown.TryGetValue(head, out var same))
                    {
                        same.Add(posting.Id);
                        continue;
                    }

                    if (!bySource.TryGetValue(posting.SourceId, out var titles))
                    {
                        bySource[posting.SourceId] = titles = [];
                    }

                    if (titles.Count < CallsPerSource * TitlesPerCall)
                    {
                        titles.Add(head);
                        unknown[head] = [posting.Id];
                    }
                }
            }

            if (found.Count > 0)
            {
                await run.Write(commands, new LearnTradesCommand([], found));
            }
        }
    }

    /// <returns>Faux quand l'IA ne répond plus, ou que les appels de la nuit sont épuisés.</returns>
    private async Task<bool> Ask(
        NightRun run, string[] titles, IReadOnlyList<Trade> trades, HashSet<string> codes, Dictionary<string, List<Guid>> postings,
        CancellationToken cancellationToken)
    {
        if (titles.Length == 0)
        {
            return true;
        }

        try
        {
            var answers = await run.Budget.Classify(cancel => assistant.Classify(titles, trades, cancel), cancellationToken);
            await Learn(run, titles, answers, codes, postings);
        }
        catch (AiUnavailable)
        {
            return false;
        }
        catch (AiOutputRejected)
        {
            // Ces noms restent inconnus : les autres appels ont leur chance.
        }

        return true;
    }

    // La liste est fermée : un code inventé est ignoré, et seuls les titres envoyés sont appris.
    private async Task Learn(
        NightRun run, string[] titles, IReadOnlyList<IReadOnlyList<string>> answers, HashSet<string> codes,
        Dictionary<string, List<Guid>> postings)
    {
        List<TradeName> names = [];
        Dictionary<Guid, IReadOnlyList<string>> found = [];
        for (var index = 0; index < titles.Length && index < answers.Count; index++)
        {
            List<string> chosen = [.. answers[index].Where(codes.Contains).Distinct().Take(TradeNames.MaxTradesPerName)];
            if (chosen.Count == 0)
            {
                continue;
            }

            names.AddRange(chosen.Select(code => new TradeName(titles[index], code)));
            foreach (var id in postings[titles[index]])
            {
                found[id] = chosen;
            }
        }

        if (names.Count > 0)
        {
            await run.Write(commands, new LearnTradesCommand(names, found));
        }
    }
}