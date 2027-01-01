using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobCatalog.Queries.GetJobSearchMonth;

/// <summary>Lectures d'administration, tous comptes : aucun filtre <c>user_id</c>, aucun compte n'en sort.</summary>
public interface IGetJobSearchMonthReader
{
    Task<MonthSearchesReadModel> Searches(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);

    Task<IReadOnlyList<MonthAiUsageReadModel>> Ai(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);

    Task<MonthCreditsReadModel> Credits(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);

    /// <summary>
    /// Les comptes à zéro (jours de <paramref name="month"/>) et les recherches rendues par le fournisseur (de <paramref name="from"/>
    /// à <paramref name="to"/>). Le compte ne sert qu'à compter les personnes différentes : il ne sort pas de l'application.
    /// </summary>
    Task<IReadOnlyList<SearchWithoutResult>> WithoutResult(
        DateOnly month, DateTimeOffset from, DateTimeOffset to, string timeZone, CancellationToken cancellationToken);
}