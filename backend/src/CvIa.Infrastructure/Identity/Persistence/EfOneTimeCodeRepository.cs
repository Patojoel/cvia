using CvIa.Domain.Identity;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Identity.Persistence;

internal sealed class EfOneTimeCodeRepository(CvIaDbContext db, OutboxWriter outbox) : IOneTimeCodeRepository
{
    private const string Rejected = "rejected";
    private const string Verified = "verified";
    private const string Confirmed = "confirmed";

    public async Task<OneTimeCodeHistory> LockAndLoadHistory(
        PhoneNumberFingerprint phoneFingerprint, DeviceId device, DateTimeOffset since, CancellationToken cancellationToken)
    {
        var fingerprint = phoneFingerprint.ToBytes();
        await LockNumber(fingerprint, cancellationToken);

        var inWindow = await db.OneTimeCodes.AsNoTracking()
            .Where(c => c.PhoneFingerprint == fingerprint && c.SentAt > since)
            .Select(c => new { c.Id, c.SentAt, c.DeviceId })
            .ToListAsync(cancellationToken);
        var latest = await db.OneTimeCodes.AsNoTracking()
            .Where(c => c.PhoneFingerprint == fingerprint)
            .OrderByDescending(c => c.SentAt)
            .Select(c => new { c.Id, c.SentAt, c.DeviceId })
            .FirstOrDefaultAsync(cancellationToken);

        var ofNumber = new List<SentCode>();
        foreach (var code in inWindow.Where(c => c.Id != latest?.Id))
        {
            ofNumber.Add(new SentCode(code.SentAt, [], new DeviceId(code.DeviceId)));
        }

        if (latest is not null)
        {
            var rejections = await db.OneTimeCodeCompletedSteps.AsNoTracking()
                .Where(s => s.OneTimeCodeId == latest.Id && s.Outcome == Rejected)
                .Select(s => s.CompletedAt)
                .ToListAsync(cancellationToken);
            ofNumber.Add(new SentCode(latest.SentAt, rejections, new DeviceId(latest.DeviceId)));
        }

        var sentToDevice = await db.OneTimeCodes.AsNoTracking()
            .Where(c => c.DeviceId == device.Value && c.SentAt > since)
            .Select(c => c.SentAt)
            .ToListAsync(cancellationToken);

        var confirmedDevices = await (
            from code in db.OneTimeCodes.AsNoTracking()
            join step in db.OneTimeCodeCompletedSteps.AsNoTracking() on code.Id equals step.OneTimeCodeId
            where code.PhoneFingerprint == fingerprint && step.Outcome == Confirmed
            group step.CompletedAt by code.DeviceId into confirmations
            select new { DeviceId = confirmations.Key, At = confirmations.Max() })
            .ToListAsync(cancellationToken);

        return new OneTimeCodeHistory(ofNumber, sentToDevice, [.. confirmedDevices.Select(c => new DeviceConfirmation(new DeviceId(c.DeviceId), c.At))]);
    }

    public async Task<DateTimeOffset?> FindNthLatestSend(string countryCode, DateTimeOffset since, int rank, CancellationToken cancellationToken) =>
        await (
            from code in db.OneTimeCodes.AsNoTracking()
            where code.SentAt > since && code.Context!.CountryCode == countryCode
            orderby code.SentAt descending
            select (DateTimeOffset?)code.SentAt)
            .Skip(rank - 1)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<OneTimeCode?> LockAndLoadLatest(PhoneNumberFingerprint phoneFingerprint, CancellationToken cancellationToken)
    {
        var fingerprint = phoneFingerprint.ToBytes();
        await LockNumber(fingerprint, cancellationToken);

        var record = await db.OneTimeCodes.AsNoTracking()
            .Include(c => c.Context)
            .Where(c => c.PhoneFingerprint == fingerprint)
            .OrderByDescending(c => c.SentAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (record is null)
        {
            return null;
        }

        var verifications = await (
            from state in db.OneTimeCodeStates.AsNoTracking()
            join step in db.OneTimeCodeCompletedSteps.AsNoTracking() on state.Id equals step.StateId
            where state.OneTimeCodeId == record.Id
            select new { state.Id, step.CompletedAt, state.DeviceId, step.Outcome })
            .ToListAsync(cancellationToken);

        return OneTimeCodeRecordMapper.ToDomain(
            record,
            [.. verifications.Select(v => new CodeVerification(
                v.Id,
                v.CompletedAt,
                new DeviceId(v.DeviceId),
                v.Outcome == Rejected ? VerificationOutcome.Rejected : VerificationOutcome.Confirmed))]);
    }

    // Sous le verrou du numéro : une vérification en cours passe avant ou après, jamais au milieu. Le contexte part avec le code (cascade).
    public async Task Withdraw(Guid codeId, CancellationToken cancellationToken)
    {
        var fingerprint = await db.OneTimeCodes.AsNoTracking()
            .Where(c => c.Id == codeId)
            .Select(c => c.PhoneFingerprint)
            .FirstOrDefaultAsync(cancellationToken);
        if (fingerprint is null)
        {
            return;
        }

        await LockNumber(fingerprint, cancellationToken);
        await db.OneTimeCodes
            .Where(c => c.Id == codeId && !db.OneTimeCodeStates.Any(s => s.OneTimeCodeId == codeId))
            .ExecuteDeleteAsync(cancellationToken);
    }

    public Task Save(OneTimeCode code, CancellationToken cancellationToken)
    {
        var snapshot = code.ToSnapshot();
        if (code.IsNew)
        {
            db.OneTimeCodes.Add(OneTimeCodeRecordMapper.ToRecord(snapshot));
        }

        foreach (var verification in snapshot.NewVerifications)
        {
            db.OneTimeCodeStates.Add(new OneTimeCodeStateRecord
            {
                Id = verification.StateId,
                OneTimeCodeId = snapshot.Id,
                Step = Verified,
                RequestedAt = verification.At,
                DeviceId = verification.Device.Value,
            });
            db.OneTimeCodeCompletedSteps.Add(new OneTimeCodeCompletedStepRecord
            {
                StateId = verification.StateId,
                OneTimeCodeId = snapshot.Id,
                Step = Verified,
                Outcome = verification.Outcome == VerificationOutcome.Rejected ? Rejected : Confirmed,
                CompletedAt = verification.At,
            });
        }

        outbox.Add(code.PullEvents());
        return Task.CompletedTask;
    }

    private async Task LockNumber(byte[] fingerprint, CancellationToken cancellationToken)
    {
        var lockKey = BitConverter.ToInt64(fingerprint, 0);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({lockKey})", cancellationToken);
    }
}