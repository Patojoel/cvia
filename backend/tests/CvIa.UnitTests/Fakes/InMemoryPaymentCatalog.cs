using CvIa.Domain.Billing.Payments;

namespace CvIa.UnitTests.Fakes;

internal sealed class InMemoryPaymentCatalog : IPaymentCatalog
{
    public Dictionary<(Guid PackId, string Country), PaymentPack> Packs { get; } = [];

    public Dictionary<(string Country, PaymentMethod Method), string> Providers { get; } = [];

    public Task<PaymentPack?> FindPack(Guid packId, string countryCode, CancellationToken cancellationToken) =>
        Task.FromResult(Packs.GetValueOrDefault((packId, countryCode)));

    public HashSet<(Guid PackId, string Country)> Withdrawn { get; } = [];

    public Task<bool> HasPack(Guid packId, string countryCode, CancellationToken cancellationToken) =>
        Task.FromResult(Packs.ContainsKey((packId, countryCode)) || Withdrawn.Contains((packId, countryCode)));

    public Task<string?> ProviderFor(string countryCode, PaymentMethod method, CancellationToken cancellationToken) =>
        Task.FromResult(Providers.GetValueOrDefault((countryCode, method)));
}