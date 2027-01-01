using CvIa.Domain.Cv;
using CvIa.Domain.Shared;

namespace CvIa.Domain.JobSearches;

/// <summary>
/// UC-096, UC-121 : une recherche d'offres. Son id vient du front. Faite chez le fournisseur, elle a une tâche (<see cref="JobSearchTask"/>)
/// et son statut se déduit d'elle ; prise dans notre base, ses offres sont là dès sa naissance.
/// </summary>
public sealed class JobSearch : AggregateRoot
{
    private JobSearch(Guid id, Guid userId, JobSearchQuery query, string queryHash, DateTimeOffset requestedAt)
        : base(id)
    {
        UserId = userId;
        Query = query;
        QueryHash = queryHash;
        RequestedAt = requestedAt;
    }

    public Guid UserId { get; }

    public JobSearchQuery Query { get; }

    /// <summary>Ce qui fait que deux recherches sont la même (R10, UC-121 R13).</summary>
    public string QueryHash { get; }

    public DateTimeOffset RequestedAt { get; }

    /// <summary>UC-096, UC-112 : une recherche chez le fournisseur, au tarif.</summary>
    public static JobSearch Request(Guid id, Guid userId, JobSearchQuery query, DateTimeOffset now)
    {
        var asked = JobSearchRules.CheckScope(JobSearchRules.Check(query), DateOnly.FromDateTime(now.UtcDateTime));
        return New(id, userId, asked, asked.Hash(), now);
    }

    /// <summary>UC-121 : des offres prises dans notre base.</summary>
    public static JobSearch Obtain(Guid id, Guid userId, JobSearchQuery query, DateTimeOffset now)
    {
        var asked = JobSearchRules.CheckPurchase(JobSearchRules.Check(query), DateOnly.FromDateTime(now.UtcDateTime));
        return New(id, userId, asked, asked.ReadyHash(), now);
    }

    public static JobSearch Restore(Guid id, Guid userId, JobSearchQuery query, string queryHash, DateTimeOffset requestedAt) =>
        new(id, userId, query, queryHash, requestedAt);

    private static JobSearch New(Guid id, Guid userId, JobSearchQuery query, string queryHash, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        return new JobSearch(id, userId, query, queryHash, now);
    }
}

/// <summary>Ce qu'une tâche IA fait pour une recherche : un contrat stocké en base.</summary>
public static class JobSearchPurposes
{
    /// <summary>Chercher les offres chez le fournisseur.</summary>
    public const string Elsewhere = "elsewhere";

    /// <summary>UC-121 R6 : trier des offres déjà données.</summary>
    public const string Rank = "rank";

    /// <summary>UC-121 R8 : chercher ailleurs ce qui manque à des offres déjà prises dans notre base.</summary>
    public const string Complete = "complete";
}

public sealed record JobSearchTask(Guid JobId, Guid UserId, Guid SearchId, string Purpose, DateTimeOffset RequestedAt);

/// <summary>Une offre trouvée. <see cref="Id"/> devient l'id de l'offre quand le candidat l'ouvre (R8) : l'ouvrir deux fois n'en crée qu'une.</summary>
public sealed record JobSearchResult(Guid Id, JobPosting Posting, OfferFit? Fit);

/// <summary>UC-096 R6 : l'ordre des offres trouvées.</summary>
public static class JobSearchResults
{
    /// <summary>
    /// Les plus proches d'abord, puis les plus récentes ; une offre sans date vient après celles du même niveau. À égalité, l'ordre reçu reste.
    /// </summary>
    public static IReadOnlyList<JobSearchResult> Order(IEnumerable<JobSearchResult> results) =>
        results.OrderBy(result => OfferFitLevels.RankOf(result.Fit?.Level))
            .ThenByDescending(result => result.Posting.PostedOn ?? DateOnly.MinValue)
            .ToList();
}

/// <summary>Écriture des recherches. Une recherche d'un autre compte est introuvable.</summary>
public interface IJobSearchRepository
{
    Task<JobSearch?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken);

    /// <summary>R10 : la dernière recherche au même résumé depuis <paramref name="since"/>.</summary>
    Task<JobSearch?> FindLatest(Guid userId, string queryHash, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>UC-121 R13 : la dernière recherche au même résumé qui a donné des offres.</summary>
    Task<Guid?> FindLatestWithOffers(Guid userId, string queryHash, CancellationToken cancellationToken);

    /// <summary>Les tâches d'une recherche, la plus ancienne d'abord.</summary>
    Task<IReadOnlyList<JobSearchTask>> ListTasks(Guid userId, Guid searchId, CancellationToken cancellationToken);

    Task AddTask(JobSearchTask task, CancellationToken cancellationToken);

    /// <summary>Les offres d'une recherche, à leur rang.</summary>
    Task<IReadOnlyList<JobSearchResult>> ListResults(Guid userId, Guid searchId, CancellationToken cancellationToken);

    /// <summary>UC-121 R6 : ce que le tri dit de chaque offre. Il ne change ni les offres ni le prix.</summary>
    Task SetFits(Guid userId, Guid searchId, IReadOnlyList<(Guid ResultId, OfferFit Fit)> fits, CancellationToken cancellationToken);

    /// <summary>Jusqu'à la fin de la transaction, les demandes de ce compte passent une à une : les limites comptent la précédente.</summary>
    Task LockAccount(Guid userId, CancellationToken cancellationToken);

    /// <summary>R13 : les recherches de ce compte, sur les 24 heures et les 30 jours avant <paramref name="now"/>.</summary>
    Task<JobSearchCounts> Count(Guid userId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>UC-112 R2 : les adresses des annonces que ce compte a déjà : trouvées par une recherche, ou montrées par une alerte.</summary>
    Task<IReadOnlySet<string>> KnownUrls(Guid userId, CancellationToken cancellationToken);

    Task Add(JobSearch search, CancellationToken cancellationToken);

    /// <summary>Ajoutées à la suite de celles déjà écrites.</summary>
    Task AddResults(JobSearch search, IReadOnlyList<JobSearchResult> results, CancellationToken cancellationToken);

    /// <summary>UC-037 : les raisons citent le CV ; il est supprimé, elles aussi. Les offres et le compte des recherches restent.</summary>
    Task ForgetReasons(Guid userId, CancellationToken cancellationToken);

    Task<JobSearchResult?> FindResult(Guid userId, Guid searchId, Guid resultId, CancellationToken cancellationToken);
}