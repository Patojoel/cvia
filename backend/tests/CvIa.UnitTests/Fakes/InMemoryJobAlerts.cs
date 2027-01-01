using CvIa.Domain.JobAlerts;

namespace CvIa.UnitTests.Fakes;

internal sealed class InMemoryJobAlerts : IJobAlertRepository
{
    public List<JobAlert> Rows { get; } = [];

    public Task<JobAlert?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Rows.SingleOrDefault(a => a.Id == id && a.UserId == userId));

    public Task<IReadOnlyList<JobAlert>> ListOfOwner(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<JobAlert>>([.. Rows.Where(a => a.UserId == userId).OrderBy(a => a.CreatedAt)]);

    public Task Save(JobAlert alert, CancellationToken cancellationToken)
    {
        Rows.Add(alert);
        return Task.CompletedTask;
    }

    public Task Delete(JobAlert alert, CancellationToken cancellationToken)
    {
        Rows.Remove(alert);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryJobAlertOffers : IJobAlertOfferRepository
{
    public List<JobAlertOffer> Rows { get; } = [];

    public Task<int> CountSince(Guid userId, DateTimeOffset since, CancellationToken cancellationToken) =>
        Task.FromResult(Rows.Count(o => o.UserId == userId && o.FoundAt >= since));

    public Task<JobAlertOffer?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Rows.SingleOrDefault(o => o.Id == id && o.UserId == userId));

    public Task Add(IReadOnlyList<JobAlertOffer> offers, CancellationToken cancellationToken)
    {
        Rows.AddRange(offers);
        return Task.CompletedTask;
    }
}