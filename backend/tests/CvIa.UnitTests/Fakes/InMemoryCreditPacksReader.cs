using CvIa.Application.Billing.Queries.GetMyCreditPacks;

namespace CvIa.UnitTests.Fakes;

/// <summary>Les packs par pays, et les pays demandés.</summary>
internal sealed class InMemoryCreditPacksReader : ICreditPacksReader
{
    private readonly List<string> _asked = [];

    public Dictionary<string, CreditPacksReadModel> ByCountry { get; } = [];

    public IReadOnlyList<string> Asked => _asked;

    public Task<CreditPacksReadModel> ForCountry(string countryCode, CancellationToken cancellationToken)
    {
        _asked.Add(countryCode);
        return Task.FromResult(ByCountry.GetValueOrDefault(countryCode, CreditPacksReadModel.None));
    }
}