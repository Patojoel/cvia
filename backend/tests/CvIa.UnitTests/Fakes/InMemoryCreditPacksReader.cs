using CvIa.Application.Billing.Queries.GetMyCreditPacks;

namespace CvIa.UnitTests.Fakes;

/// <summary>Les packs par pays, et les pays demandés.</summary>
internal sealed class InMemoryCreditPacksReader : ICreditPacksReader
{
    private readonly List<string> _asked = [];

    public Dictionary<string, CreditPacksReadModel> ByCountry { get; } = [];

    public IReadOnlyList<string> Asked => _asked;

    public List<string> Languages { get; } = [];

    public Task<CreditPacksReadModel> ForCountry(string countryCode, string language, CancellationToken cancellationToken)
    {
        Languages.Add(language);
        _asked.Add(countryCode);
        return Task.FromResult(ByCountry.GetValueOrDefault(countryCode, CreditPacksReadModel.None));
    }
}