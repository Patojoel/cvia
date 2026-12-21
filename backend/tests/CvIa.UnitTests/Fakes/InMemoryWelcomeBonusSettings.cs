using CvIa.Domain.Billing;

namespace CvIa.UnitTests.Fakes;

internal sealed class InMemoryWelcomeBonusSettings : IWelcomeBonusSettings
{
    private readonly Dictionary<string, int> _credits = [];

    public InMemoryWelcomeBonusSettings With(string countryCode, int credits)
    {
        _credits[countryCode] = credits;
        return this;
    }

    public Task<int> CreditsFor(string countryCode, CancellationToken cancellationToken) =>
        Task.FromResult(_credits.GetValueOrDefault(countryCode));
}