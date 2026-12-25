namespace CvIa.Application.JobSearches.Queries.ListMyJobSearches;

/// <summary>Une recherche dans la liste.</summary>
/// <param name="Id">L'id de la recherche.</param>
/// <param name="Job">Le métier cherché.</param>
/// <param name="Town">La ville, ou vide pour tout le pays.</param>
/// <param name="Status">searching, ready ou failed.</param>
/// <param name="ErrorCode">Si failed, pourquoi.</param>
/// <param name="OfferCount">Le nombre d'offres trouvées.</param>
/// <param name="RequestedAt">Quand la recherche a été demandée.</param>
public sealed record JobSearchSummary(
    Guid Id, string Job, string Town, string Status, string? ErrorCode, int OfferCount, DateTimeOffset RequestedAt);