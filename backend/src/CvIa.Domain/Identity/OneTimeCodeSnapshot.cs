namespace CvIa.Domain.Identity;

public sealed record OneTimeCodeSnapshot(
    Guid Id,
    PhoneNumberFingerprint PhoneFingerprint,
    DeviceId Device,
    byte[] CodeHash,
    DateTimeOffset SentAt,
    DateTimeOffset ExpiresAt,
    OneTimeCodeContext Context,
    int Version,
    IReadOnlyList<CodeVerification> NewVerifications);