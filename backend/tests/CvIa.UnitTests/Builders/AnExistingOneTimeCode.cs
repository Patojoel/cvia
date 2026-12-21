using CvIa.Domain.Identity;

namespace CvIa.UnitTests.Builders;

/// <summary>Un code déjà envoyé, avec ses vérifications passées : le point de départ des tests de <c>Verify</c>.</summary>
internal sealed class AnExistingOneTimeCode
{
    public static readonly DateTimeOffset SentAt = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    public static readonly DeviceId Device = new(Guid.Parse("0193d5a0-0000-7000-8000-0000000000d1"));
    public static readonly PhoneNumberFingerprint Fingerprint = PhoneNumberFingerprint.FromBytes(new byte[32]);

    private readonly List<CodeVerification> _verifications = [];

    public static byte[] RightHash => [1, 2, 3];

    public static byte[] WrongHash => [9, 9, 9];

    public static AnExistingOneTimeCode Sent() => new();

    public AnExistingOneTimeCode Rejected(DateTimeOffset at)
    {
        _verifications.Add(new CodeVerification(Guid.CreateVersion7(), at, Device, VerificationOutcome.Rejected));
        return this;
    }

    public AnExistingOneTimeCode Confirmed(DateTimeOffset at, DeviceId? device = null)
    {
        _verifications.Add(new CodeVerification(Guid.CreateVersion7(), at, device ?? Device, VerificationOutcome.Confirmed));
        return this;
    }

    private Guid? _requestedBy;

    /// <summary>Un code d'ajout de numéro (UC-012), demandé par ce compte.</summary>
    public AnExistingOneTimeCode RequestedBy(Guid userId)
    {
        _requestedBy = userId;
        return this;
    }

    public OneTimeCode Build() => OneTimeCode.Restore(
        new OneTimeCodeSnapshot(
            Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1"),
            Fingerprint,
            Device,
            RightHash,
            SentAt,
            SentAt.AddSeconds(300),
            new OneTimeCodeContext("CM", OtpChannel.Sms, UiLanguage.Fr, "2026-12-20", _requestedBy),
            Version: 0,
            NewVerifications: []),
        _verifications);
}