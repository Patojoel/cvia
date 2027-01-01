using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.JobSearches.Providers;

/// <summary>
/// UC-112 : les offres de Google, de LinkedIn et de JobsPipe, cherchées ensemble par des outils d'Apify. Une source en panne n'arrête pas les
/// autres (R8). À distance, seul JobsPipe est interrogé : le filtre des deux autres ne marche pas (mesuré le 2026-12-28).
/// </summary>
internal sealed class ApifyJobSearchProvider(ApifyClient apify, IOptions<ApifyOptions> options, TimeProvider clock) : IJobSearchProvider
{
    /// <summary>Outils d'une recherche, au plus : chacun dépense jusqu'à <see cref="ApifyOptions.MaxChargeUsd"/>, pour 10 offres comme pour 20.</summary>
    public const int ToolsPerSearch = 3;

    public static ProviderAllowance AllowanceOf(ApifyOptions options) =>
        ProviderAllowance.Of(options.MonthlyBudgetUsd, options.MaxChargeUsd * ToolsPerSearch);

    public async Task<IReadOnlyList<FoundPosting>> Find(JobSearchQuery query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        List<Task<IReadOnlyList<FoundPosting>>> sources = [Ask<JobsPipe.Item>(options.Value.JobsPipeActor, JobsPipe.InputOf(query, today), JobsPipe.ToPosting)];
        if (!query.IsRemote)
        {
            // Les sites locaux d'abord : ils passent devant quand il y a trop d'offres.
            sources.InsertRange(
                0,
                [
                    Ask<GoogleJobs.Item>(options.Value.GoogleActor, GoogleJobs.InputOf(query, today), GoogleJobs.ToPosting),
                    Ask<LinkedInJobs.Item>(options.Value.LinkedInActor, LinkedInJobs.InputOf(query, today), LinkedInJobs.ToPosting),
                ]);
        }

        var found = new List<IReadOnlyList<FoundPosting>>();
        foreach (var source in sources)
        {
            try
            {
                found.Add(await source);
            }
            catch (JobSearchUnavailable)
            {
                // Déjà journalisé ; les autres sources suffisent.
            }
        }

        return found.Count == 0 ? throw new JobSearchUnavailable() : InTurn(found);

        async Task<IReadOnlyList<FoundPosting>> Ask<TItem>(string actor, object input, Func<TItem, FoundPosting> read)
            where TItem : class =>
            (await apify.Run<TItem>(actor, input, query.Offers, cancellationToken)).Select(read).ToList();
    }

    /// <summary>Une offre de chaque source à tour de rôle : aucune ne remplit la liste à elle seule.</summary>
    private static List<FoundPosting> InTurn(List<IReadOnlyList<FoundPosting>> sources) =>
        sources.SelectMany(source => source.Select((posting, rank) => (posting, rank))).OrderBy(found => found.rank).Select(found => found.posting).ToList();
}