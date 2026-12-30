using System.Security.Cryptography;

using CvIa.Domain.Identity.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Identity;

/// <summary>
/// Un code à envoyer. La ligne est retirée si le message n'est certainement pas parti (UC-111) : un code gardé compte comme envoyé.
/// Seul le dernier code d'un numéro est vérifié (« remplacé » se déduit).
/// </summary>
public sealed class OneTimeCode : AggregateRoot
{
    private readonly NewOneTimeCode _data;
    private readonly DateTimeOffset _sentAt;
    private readonly DateTimeOffset _expiresAt;
    private readonly List<CodeVerification> _verifications;
    private readonly List<CodeVerification> _newVerifications = [];

    private OneTimeCode(NewOneTimeCode data, DateTimeOffset sentAt, DateTimeOffset expiresAt)
        : base(data.Id)
    {
        _data = data;
        _sentAt = sentAt;
        _expiresAt = expiresAt;
        _verifications = [];
    }

    private OneTimeCode(OneTimeCodeSnapshot snapshot, IReadOnlyList<CodeVerification> verifications)
        : base(snapshot.Id, snapshot.Version)
    {
        _data = new NewOneTimeCode(snapshot.Id, snapshot.PhoneFingerprint, snapshot.Device, snapshot.CodeHash, snapshot.Context);
        _sentAt = snapshot.SentAt;
        _expiresAt = snapshot.ExpiresAt;
        _verifications = [.. verifications];
    }

    internal static OneTimeCode Sent(NewOneTimeCode data, DateTimeOffset sentAt, TimeSpan lifetime) =>
        new(data, sentAt, sentAt + lifetime);

    /// <summary>Recharge un code envoyé avec ses vérifications passées.</summary>
    public static OneTimeCode Restore(OneTimeCodeSnapshot snapshot, IReadOnlyList<CodeVerification> verifications) =>
        new(snapshot, verifications);

    /// <summary>
    /// Vérifie le code saisi (UC-003), dans l'ordre : appareil d'origine, compte demandeur (UC-012, <c>null</c> pour une connexion), numéro bloqué, code déjà utilisé, expiré, faux, bon.
    /// Un faux code est enregistré avant le refus ; le troisième bloque le numéro.
    /// </summary>
    public CodeConfirmation Verify(
        byte[] candidateHash,
        DeviceId device,
        Guid stateId,
        DateTimeOffset now,
        OtpPolicy policy,
        Guid? requestedBy = null,
        OneTimeCodePurpose purpose = OneTimeCodePurpose.SignIn)
    {
        // Seul l'appareil qui a demandé le code peut le vérifier : un autre ne peut ni le deviner, ni compter de faux
        // (donc bloquer le numéro), ni savoir qu'un code existe.
        if (device != _data.Device)
        {
            throw new OtpExpired();
        }

        // UC-012 R6, UC-010 : un code ne sert qu'au compte qui l'a demandé et qu'à ce pour quoi il a été demandé ; un code de
        // connexion n'ajoute ni ne supprime rien. Même réponse qu'« aucun code », et rien n'est compté.
        if (requestedBy != _data.Context.RequestedBy || purpose != _data.Context.Purpose)
        {
            throw new OtpExpired();
        }

        EnsureNotLocked(now, policy);

        var firstUse = _verifications.Where(v => v.Outcome == VerificationOutcome.Confirmed).MinBy(v => v.At);
        if (firstUse is not null)
        {
            var sameCode = CryptographicOperations.FixedTimeEquals(candidateHash, _data.CodeHash);
            if (!sameCode || firstUse.Device != device || now >= firstUse.At + policy.VerificationReplay)
            {
                throw new OtpNoLongerValid();
            }

            return Confirm(device, stateId, now);
        }

        if (now >= _expiresAt)
        {
            throw new OtpExpired();
        }

        if (!CryptographicOperations.FixedTimeEquals(candidateHash, _data.CodeHash))
        {
            Reject(device, stateId, now, policy);
        }

        return Confirm(device, stateId, now);
    }

    public OneTimeCodeSnapshot ToSnapshot() =>
        new(Id, _data.PhoneFingerprint, _data.Device, _data.CodeHash, _sentAt, _expiresAt, _data.Context, Version, [.. _newVerifications]);

    private void EnsureNotLocked(DateTimeOffset now, OtpPolicy policy)
    {
        var rejections = _verifications.Where(v => v.Outcome == VerificationOutcome.Rejected).Order(ByTime).ToList();
        if (rejections.Count < policy.MaxAttempts)
        {
            return;
        }

        var lockedUntil = rejections[policy.MaxAttempts - 1].At + policy.Lockout;
        if (now < lockedUntil)
        {
            throw new PhoneNumberLocked((int)Math.Ceiling((lockedUntil - now).TotalSeconds));
        }
    }

    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    private void Reject(DeviceId device, Guid stateId, DateTimeOffset now, OtpPolicy policy)
    {
        Add(new CodeVerification(stateId, now, device, VerificationOutcome.Rejected));
        var rejected = _verifications.Count(v => v.Outcome == VerificationOutcome.Rejected);
        if (rejected >= policy.MaxAttempts)
        {
            throw new PhoneNumberLockedByAttempts((int)policy.Lockout.TotalSeconds);
        }

        throw new OtpInvalid(policy.MaxAttempts - rejected);
    }

    private CodeConfirmation Confirm(DeviceId device, Guid stateId, DateTimeOffset now)
    {
        Add(new CodeVerification(stateId, now, device, VerificationOutcome.Confirmed));
        return new CodeConfirmation(_data.PhoneFingerprint, _data.Context);
    }

    private void Add(CodeVerification verification)
    {
        _verifications.Add(verification);
        _newVerifications.Add(verification);
    }

    private static readonly Comparer<CodeVerification> ByTime = Comparer<CodeVerification>.Create((a, b) => a.At.CompareTo(b.At));
}