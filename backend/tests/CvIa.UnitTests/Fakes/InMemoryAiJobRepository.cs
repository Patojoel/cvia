using CvIa.Domain.Ai;

namespace CvIa.UnitTests.Fakes;

/// <summary>Les tâches IA et leurs entrées ; comme en base, l'entrée s'efface quand la tâche se termine.</summary>
internal sealed class InMemoryAiJobRepository : IAiJobRepository
{
    private readonly Dictionary<Guid, AiJob> _jobs = [];
    private readonly Dictionary<Guid, AiJobInput> _inputs = [];

    public IReadOnlyCollection<AiJob> Jobs => _jobs.Values;

    public void Has(params IEnumerable<AiJob> jobs)
    {
        foreach (var job in jobs)
        {
            _jobs[job.Id] = job;
        }
    }

    public Task<AiJob?> Find(Guid userId, Guid jobId, CancellationToken cancellationToken) =>
        Task.FromResult(_jobs.Values.SingleOrDefault(j => j.Id == jobId && j.UserId == userId));

    public Task<AiJob?> FindByKey(Guid userId, string idempotencyKey, CancellationToken cancellationToken) =>
        Task.FromResult(_jobs.Values.SingleOrDefault(j => j.IdempotencyKey == idempotencyKey && j.UserId == userId));

    public Task<int> CountSince(Guid userId, string kind, DateTimeOffset since, CancellationToken cancellationToken) =>
        Task.FromResult(_jobs.Values.Count(j => j.UserId == userId && j.Kind == kind && j.RequestedAt >= since));

    public Task<int> CountFailedSince(Guid userId, string errorCode, DateTimeOffset since, CancellationToken cancellationToken) =>
        Task.FromResult(_jobs.Values.Count(j => j.UserId == userId && j.Completion is { } end && end.ErrorCode == errorCode && end.CompletedAt >= since));

    public Task<AiJobInput?> FindInput(Guid userId, Guid jobId, CancellationToken cancellationToken) =>
        Task.FromResult(_jobs.TryGetValue(jobId, out var job) && job.UserId == userId ? _inputs.GetValueOrDefault(jobId) : null);

    public Task Save(AiJob job, AiJobInput? input, CancellationToken cancellationToken)
    {
        _jobs[job.Id] = job;
        if (job.Completion is not null)
        {
            _inputs.Remove(job.Id);
        }
        else if (input is not null)
        {
            _inputs[job.Id] = input;
        }

        return Task.CompletedTask;
    }
}