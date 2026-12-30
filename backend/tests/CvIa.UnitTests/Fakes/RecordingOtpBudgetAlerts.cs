using CvIa.Domain.Identity;

namespace CvIa.UnitTests.Fakes;

internal sealed class RecordingOtpBudgetAlerts : IOtpBudgetAlerts
{
    private readonly List<string> _countries = [];

    private readonly List<string> _halfUsed = [];

    private readonly List<string> _ordinaryRefused = [];

    public IReadOnlyList<string> OrdinaryRefused => _ordinaryRefused;

    public IReadOnlyList<string> Countries => _countries;

    public IReadOnlyList<string> HalfUsed => _halfUsed;

    public void BudgetHalfUsed(string countryCode) => _halfUsed.Add(countryCode);

    public void BudgetReached(string countryCode) => _countries.Add(countryCode);

    public void OrdinaryRequestsRefused(string countryCode) => _ordinaryRefused.Add(countryCode);
}