using CvIa.Application.Billing.Queries.GetMyCredits;

namespace CvIa.UnitTests.Fakes;

/// <summary>Le solde d'un compte ; 0 pour un compte sans mouvement.</summary>
internal sealed class InMemoryMyCreditsReader : IMyCreditsReader
{
    public Dictionary<Guid, MyCreditsReadModel> ByUser { get; } = [];

    public Task<MyCreditsReadModel> Read(Guid userId, int maxEntries, CancellationToken cancellationToken) =>
        Task.FromResult(ByUser.GetValueOrDefault(userId, new MyCreditsReadModel(0, 0, [], 0)));
}