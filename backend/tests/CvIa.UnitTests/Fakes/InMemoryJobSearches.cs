using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.Cv;
using CvIa.Domain.JobSearches;

namespace CvIa.UnitTests.Fakes;

internal sealed class InMemoryJobSearches : IJobSearchRepository
{
    public List<JobSearch> Searches { get; } = [];

    public List<(Guid SearchId, JobSearchResult Result)> Results { get; } = [];

    public List<JobSearchTask> Tasks { get; } = [];

    /// <summary>Ce que les limites comptent, fixé par le test.</summary>
    public JobSearchCounts Counts { get; set; } = new(0, 0, 0);

    public Task<JobSearch?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Searches.SingleOrDefault(s => s.Id == id && s.UserId == userId));

    public Task<JobSearch?> FindLatest(Guid userId, string queryHash, DateTimeOffset since, CancellationToken cancellationToken) =>
        Task.FromResult(Searches.LastOrDefault(s => s.UserId == userId && s.QueryHash == queryHash && s.RequestedAt >= since));

    public Task<Guid?> FindLatestWithOffers(Guid userId, string queryHash, CancellationToken cancellationToken) =>
        Task.FromResult(Searches.LastOrDefault(s => s.UserId == userId && s.QueryHash == queryHash
            && Results.Exists(r => r.SearchId == s.Id))?.Id);

    public Task<IReadOnlyList<JobSearchTask>> ListTasks(Guid userId, Guid searchId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<JobSearchTask>>([.. Tasks.Where(t => t.UserId == userId && t.SearchId == searchId)]);

    public Task AddTask(JobSearchTask task, CancellationToken cancellationToken)
    {
        Tasks.Add(task);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<JobSearchResult>> ListResults(Guid userId, Guid searchId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<JobSearchResult>>([.. Results.Where(r => r.SearchId == searchId).Select(r => r.Result)]);

    public Task SetFits(Guid userId, Guid searchId, IReadOnlyList<(Guid ResultId, OfferFit Fit)> fits, CancellationToken cancellationToken) =>
        Task.CompletedTask;

    public Task LockAccount(Guid userId, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<JobSearchCounts> Count(Guid userId, DateTimeOffset now, CancellationToken cancellationToken) => Task.FromResult(Counts);

    public Task<IReadOnlySet<string>> KnownUrls(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<string>>(new HashSet<string>());

    public Task Add(JobSearch search, CancellationToken cancellationToken)
    {
        Searches.Add(search);
        return Task.CompletedTask;
    }

    public Task AddResults(JobSearch search, IReadOnlyList<JobSearchResult> results, CancellationToken cancellationToken)
    {
        Results.AddRange(results.Select(result => (search.Id, result)));
        return Task.CompletedTask;
    }

    public Task ForgetReasons(Guid userId, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<JobSearchResult?> FindResult(Guid userId, Guid searchId, Guid resultId, CancellationToken cancellationToken) =>
        Task.FromResult(Results.Where(r => r.SearchId == searchId && r.Result.Id == resultId).Select(r => r.Result).SingleOrDefault());
}

internal sealed class FixedJobSearchCv(CvDocument? cv) : IJobSearchCvReader
{
    public Task<CvDocument?> Find(Guid userId, Guid? tailoredCvId, CancellationToken cancellationToken) => Task.FromResult(cv);
}