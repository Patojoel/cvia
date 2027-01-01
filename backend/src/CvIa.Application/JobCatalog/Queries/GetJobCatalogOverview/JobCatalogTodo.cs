using CvIa.Application.JobCatalog.Ports;

namespace CvIa.Application.JobCatalog.Queries.GetJobCatalogOverview;

/// <summary>UC-122 R6 : la liste « à traiter », dans l'ordre d'urgence.</summary>
public static class JobCatalogTodo
{
    public const string SourceBroken = "source_broken";
    public const string SourceDiscarded = "source_discarded";
    public const string CountryBelow = "country_below";
    public const string AiCapReached = "ai_cap_reached";
    public const string ApifyLow = "apify_low";
    public const string NoReading = "no_reading";

    private const decimal LowApifyUsd = 1m;

    private static readonly string[] Urgency = [SourceBroken, SourceDiscarded, CountryBelow, AiCapReached, ApifyLow, NoReading];

    /// <summary><c>sources</c> : les sources en panne ou écartées, déjà rangées par pays et par nom.</summary>
    public static IReadOnlyList<JobCatalogTodoReadModel> Of(
        IReadOnlyList<JobCatalogTodoReadModel> sources,
        IReadOnlyList<PreparedCountryReadModel> countries,
        JobCatalogLimits limits,
        bool isAiCapReached,
        ApifyBudgetReadModel? apify,
        bool isNightWithoutReading)
    {
        ArgumentNullException.ThrowIfNull(countries);
        ArgumentNullException.ThrowIfNull(limits);
        List<JobCatalogTodoReadModel> todo = [.. sources];
        // UC-119 R12 : un pays prêt le reste sous le seuil ; le suivi le signale.
        todo.AddRange(countries
            .Where(country => country.ReadySince is not null
                && (country.Sources.Active < limits.MinActiveSources || country.OpenPostings < limits.MinOpenPostings))
            .Select(country => new JobCatalogTodoReadModel(CountryBelow, country.CountryCode)));
        if (isAiCapReached)
        {
            todo.Add(new JobCatalogTodoReadModel(AiCapReached));
        }

        if (apify is { RemainingUsd: < LowApifyUsd })
        {
            todo.Add(new JobCatalogTodoReadModel(ApifyLow));
        }

        if (isNightWithoutReading)
        {
            todo.Add(new JobCatalogTodoReadModel(NoReading));
        }

        // Tri stable : l'ordre par pays et par nom reste dans chaque genre.
        return [.. todo.OrderBy(item => Array.IndexOf(Urgency, item.Kind))];
    }
}