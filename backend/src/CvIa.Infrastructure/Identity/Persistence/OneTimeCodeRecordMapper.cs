using CvIa.Domain.Identity;

namespace CvIa.Infrastructure.Identity.Persistence;

internal static class OneTimeCodeRecordMapper
{
    public static OneTimeCode ToDomain(OneTimeCodeRecord record, IReadOnlyList<CodeVerification> verifications) =>
        OneTimeCode.Restore(
            new OneTimeCodeSnapshot(
                record.Id,
                PhoneNumberFingerprint.FromBytes(record.PhoneFingerprint),
                new DeviceId(record.DeviceId),
                record.CodeHash,
                record.SentAt,
                record.ExpiresAt,
                new OneTimeCodeContext(
                    record.Context!.CountryCode,
                    IdentityCodes.ParseChannel(record.Context.Channel),
                    IdentityCodes.ParseLanguage(record.Context.UiLanguage),
                    record.Context.TermsVersion,
                    record.Context.RequestedByUserId,
                    IdentityCodes.ParsePurpose(record.Context.Purpose)),
                record.Version,
                NewVerifications: []),
            verifications);

    public static OneTimeCodeRecord ToRecord(OneTimeCodeSnapshot code) => new()
    {
        Id = code.Id,
        PhoneFingerprint = code.PhoneFingerprint.ToBytes(),
        DeviceId = code.Device.Value,
        CodeHash = code.CodeHash,
        SentAt = code.SentAt,
        ExpiresAt = code.ExpiresAt,
        Version = code.Version,
        Context = new OneTimeCodeContextRecord
        {
            OneTimeCodeId = code.Id,
            CountryCode = code.Context.CountryCode,
            Channel = code.Context.Channel.Code(),
            UiLanguage = code.Context.Language.Code(),
            TermsVersion = code.Context.TermsVersion,
            RequestedByUserId = code.Context.RequestedBy,
            Purpose = code.Context.Purpose.Code(),
        },
    };
}