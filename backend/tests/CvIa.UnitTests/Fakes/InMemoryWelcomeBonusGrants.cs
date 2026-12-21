using CvIa.Domain.Billing;

namespace CvIa.UnitTests.Fakes;

internal sealed class InMemoryWelcomeBonusGrants : IWelcomeBonusGrants
{
    private readonly Dictionary<string, DateTimeOffset> _grants = [];

    public IReadOnlyDictionary<string, DateTimeOffset> Grants => _grants;

    public void Seed(byte[] fingerprint, DateTimeOffset grantedAt) => _grants[Convert.ToBase64String(fingerprint)] = grantedAt;

    public Task<bool> HasBeenGranted(byte[] fingerprint, CancellationToken cancellationToken) =>
        Task.FromResult(_grants.ContainsKey(Convert.ToBase64String(fingerprint)));

    public Task Add(byte[] fingerprint, DateTimeOffset grantedAt, CancellationToken cancellationToken)
    {
        _grants.Add(Convert.ToBase64String(fingerprint), grantedAt);
        return Task.CompletedTask;
    }
}