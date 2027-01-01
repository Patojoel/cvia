namespace CvIa.Application.JobCatalog.Queries.GetJobCatalogOverview;

public interface IGetJobCatalogOverviewReader
{
    Task<IReadOnlyList<PreparedCountryReadModel>> Countries(DateOnly today, CancellationToken cancellationToken);

    /// <summary>
    /// La dernière nuit, sans <c>MaxAiReadings</c>. <c>Failures</c> : toutes les sources en échec ou refusées, sans leurs nuits.
    /// </summary>
    Task<LastNightReadModel?> LastNight(string timeZone, CancellationToken cancellationToken);

    /// <summary>
    /// UC-122 R6 : les sources en panne (ou coupées pour pages refusées), puis celles que la nuit a écartées, par pays et par nom,
    /// sans leur dernière lecture.
    /// </summary>
    Task<IReadOnlyList<JobCatalogTodoReadModel>> SourcesToHandle(
        DateOnly night, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>Une source active depuis avant <paramref name="since"/>, et aucune liste lue depuis <paramref name="night"/>.</summary>
    Task<bool> IsNightWithoutReading(DateOnly night, DateTimeOffset since, CancellationToken cancellationToken);
}