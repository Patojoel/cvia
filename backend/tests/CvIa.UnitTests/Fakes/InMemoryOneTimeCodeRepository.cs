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

    // Comme en base : seules les vérifications rejetées du dernier code servent au blocage.
    private List<DateTimeOffset> RejectionsOf(Guid codeId) =>
        [.. VerificationsOf(codeId).Where(v => v.Outcome == VerificationOutcome.Rejected).Select(v => v.At)];

    public Task<OneTimeCodeHistory> LockAndLoadHistory(
        PhoneNumberFingerprint phoneFingerprint, DeviceId device, DateTimeOffset since, CancellationToken cancellationToken)
    {
        var ofNumber = _saved.Where(code => code.PhoneFingerprint.Equals(phoneFingerprint)).OrderByDescending(code => code.SentAt).ToList();
        var kept = ofNumber.Where((code, index) => index == 0 || code.SentAt > since)
            .Select((code, index) => new SentCode(code.SentAt, index == 0 ? RejectionsOf(code.Id) : [], code.Device));
        var ofDevice = _saved.Where(code => code.Device == device && code.SentAt > since).Select(code => code.SentAt);
        var confirmed = ofNumber
            .SelectMany(code => VerificationsOf(code.Id).Where(v => v.Outcome == VerificationOutcome.Confirmed).Select(v => (code.Device, v.At)))
            .GroupBy(c => c.Device)
            .Select(group => new DeviceConfirmation(group.Key, group.Max(c => c.At)));
        return Task.FromResult(new OneTimeCodeHistory([.. kept], [.. ofDevice], [.. confirmed]));
    }

    public Task<DateTimeOffset?> FindNthLatestSend(string countryCode, DateTimeOffset since, int rank, CancellationToken cancellationToken) =>
        Task.FromResult(_saved.Where(code => code.Context.CountryCode == countryCode && code.SentAt > since)
            .OrderByDescending(code => code.SentAt)
            .Skip(rank - 1)
            .Select(code => (DateTimeOffset?)code.SentAt)
            .FirstOrDefault());

    public Task<OneTimeCode?> LockAndLoadLatest(PhoneNumberFingerprint phoneFingerprint, CancellationToken cancellationToken)
    {
        var latest = _saved.Where(code => code.PhoneFingerprint.Equals(phoneFingerprint)).MaxBy(code => code.SentAt);
        return Task.FromResult(latest is null ? null : OneTimeCode.Restore(latest, VerificationsOf(latest.Id)));
    }

    public Task Withdraw(Guid codeId, CancellationToken cancellationToken)
    {
        if (VerificationsOf(codeId).Count == 0)
        {
            _saved.RemoveAll(code => code.Id == codeId);
        }

        return Task.CompletedTask;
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