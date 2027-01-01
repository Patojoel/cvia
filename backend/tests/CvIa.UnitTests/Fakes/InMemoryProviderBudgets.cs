using CvIa.Domain.JobSearches;

namespace CvIa.UnitTests.Fakes;

public sealed class InMemoryProviderBudgets : IProviderBudgetRepository
{
    private readonly Dictionary<string, ProviderBudget> _budgets = [];

    public List<DateTimeOffset> Launched { get; } = [];

    public int Locks { get; private set; }

    public Task<ProviderBudget?> Find(string provider, CancellationToken cancellationToken) =>
        Task.FromResult(_budgets.GetValueOrDefault(provider));

    public Task<ProviderBudget?> Lock(string provider, CancellationToken cancellationToken)
    {
        Locks++;
        return Find(provider, cancellationToken);
    }

    public Task<int> CountSearchesSince(DateTimeOffset since, DateTimeOffset pendingSince, CancellationToken cancellationToken) =>
        Task.FromResult(Launched.Count(at => at >= since));

    public Task Save(ProviderBudget budget, CancellationToken cancellationToken)
    {
        _budgets[budget.Provider] = budget;
        return Task.CompletedTask;
    }
}