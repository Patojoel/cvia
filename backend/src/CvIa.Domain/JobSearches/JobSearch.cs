using CvIa.Domain.Cv;
using CvIa.Domain.Shared;

namespace CvIa.Domain.JobSearches;

/// <summary>
/// UC-096 : une recherche d'offres payée au nombre d'offres trouvées (UC-112 R2), faite par une tâche (<see cref="JobId"/>). Son statut se déduit de la tâche ; ses offres
/// s'écrivent une fois. Son id vient du front.
/// </summary>
public sealed class JobSearch : AggregateRoot
{
    private JobSearch(Guid id, Guid userId, Guid jobId, JobSearchQuery query, DateTimeOffset requestedAt)
        : base(id)
    {
        UserId = userId;
        JobId = jobId;
        Query = query;
        RequestedAt = requestedAt;
    }

    public Guid UserId { get; }

    public Guid JobId { get; }

    public JobSearchQuery Query { get; }

    public DateTimeOffset RequestedAt { get; }

    public static JobSearch Request(Guid id, Guid userId, Guid jobId, JobSearchQuery query, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(jobId, Guid.Empty);
        var asked = JobSearchRules.CheckScope(JobSearchRules.Check(query), DateOnly.FromDateTime(now.UtcDateTime));
        return new JobSearch(id, userId, jobId, asked, now);
    }

    public static JobSearch Restore(Guid id, Guid userId, Guid jobId, JobSearchQuery query, DateTimeOffset requestedAt) =>
        new(id, userId, jobId, query, requestedAt);
}

/// <summary>Une offre trouvée. <see cref="Id"/> devient l'id de l'offre quand le candidat l'ouvre (R8) : l'ouvrir deux fois n'en crée qu'une.</summary>
public sealed record JobSearchResult(Guid Id, JobPosting Posting, OfferFit? Fit);

/// <summary>UC-096 R6 : l'ordre des offres trouvées.</summary>
public static class JobSearchResults
{
    /// <summary>Les plus proches d'abord, puis les plus récentes ; une offre sans date vient après celles du même niveau.</summary>
    public static IReadOnlyList<(JobPosting Posting, OfferFit? Fit)> Order(IReadOnlyList<JobPosting> postings, IReadOnlyList<OfferFit?> fits) =>
        postings.Select((posting, index) => (Posting: posting, Fit: index < fits.Count ? fits[index] : null))
            .OrderBy(offer => OfferFitLevels.RankOf(offer.Fit?.Level))
            .ThenByDescending(offer => offer.Posting.PostedOn ?? DateOnly.MinValue)
            .ToList();
}

/// <summary>Écriture des recherches. Une recherche d'un autre compte est introuvable.</summary>
public interface IJobSearchRepository
{
    Task<JobSearch?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken);

    /// <summary>R10 : la dernière recherche au même résumé depuis <paramref name="since"/>.</summary>
    Task<JobSearch?> FindLatest(Guid userId, string queryHash, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>R13 : les recherches de ce compte, sur les 24 heures et les 30 jours avant <paramref name="now"/>.</summary>
    Task<JobSearchCounts> Count(Guid userId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>R13 : les recherches de tous les comptes depuis <paramref name="since"/>, pour le budget ; une de 20 offres en vaut deux.</summary>
    Task<int> CountAllSince(DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>UC-112 R2 : les adresses des annonces que ce compte a déjà : trouvées par une recherche, ou montrées par une alerte.</summary>
    Task<IReadOnlySet<string>> KnownUrls(Guid userId, CancellationToken cancellationToken);

    Task Add(JobSearch search, CancellationToken cancellationToken);

    Task AddResults(JobSearch search, IReadOnlyList<JobSearchResult> results, CancellationToken cancellationToken);

    /// <summary>UC-037 : les raisons citent le CV ; il est supprimé, elles aussi. Les offres et le compte des recherches restent.</summary>
    Task ForgetReasons(Guid userId, CancellationToken cancellationToken);

    Task<JobSearchResult?> FindResult(Guid userId, Guid searchId, Guid resultId, CancellationToken cancellationToken);
}