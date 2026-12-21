using CvIa.Domain.Identity;

namespace CvIa.UnitTests.Fakes;

/// <summary>Reproduit ce que l'intégration prouve : les codes du numéro de la fenêtre et le dernier, les envois de l'appareil, les vérifications gardées.</summary>
internal sealed class InMemoryOneTimeCodeRepository : IOneTimeCodeRepository
{
    private readonly List<OneTimeCodeSnapshot> _saved = [];
    private readonly Dictionary<Guid, List<CodeVerification>> _verifications = [];

    public IReadOnlyList<OneTimeCodeSnapshot> Saved => _saved;

    public IReadOnlyList<CodeVerification> VerificationsOf(Guid codeId) =>
        _verifications.TryGetValue(codeId, out var list) ? list : [];

    public Task<OneTimeCodeHistory> LockAndLoadHistory(
        PhoneNumberFingerprint phoneFingerprint, DeviceId device, DateTimeOffset since, CancellationToken cancellationToken)
    {
        var ofNumber = _saved.Where(code => code.PhoneFingerprint.Equals(phoneFingerprint)).OrderByDescending(code => code.SentAt).ToList();
        var kept = ofNumber.Where((code, index) => index == 0 || code.SentAt > since).Select(code => new SentCode(code.SentAt, [], code.Device));
        var ofDevice = _saved.Where(code => code.Device == device && code.SentAt > since).Select(code => code.SentAt);
        return Task.FromResult(new OneTimeCodeHistory([.. kept], [.. ofDevice]));
    }

    public Task<OneTimeCode?> LockAndLoadLatest(PhoneNumberFingerprint phoneFingerprint, CancellationToken cancellationToken)
    {
        var latest = _saved.Where(code => code.PhoneFingerprint.Equals(phoneFingerprint)).MaxBy(code => code.SentAt);
        return Task.FromResult(latest is null ? null : OneTimeCode.Restore(latest, VerificationsOf(latest.Id)));
    }

    public Task Save(OneTimeCode code, CancellationToken cancellationToken)
    {
        var snapshot = code.ToSnapshot();
        if (code.IsNew)
        {
            _saved.Add(snapshot);
        }

        if (!_verifications.TryGetValue(snapshot.Id, out var list))
        {
            _verifications[snapshot.Id] = list = [];
        }

        list.AddRange(snapshot.NewVerifications);
        return Task.CompletedTask;
    }
}