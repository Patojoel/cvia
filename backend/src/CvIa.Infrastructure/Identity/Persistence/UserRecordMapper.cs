using CvIa.Domain.Identity;

namespace CvIa.Infrastructure.Identity.Persistence;

internal static class UserRecordMapper
{
    public static UserRecord ToRecord(UserSnapshot user) => new()
    {
        Id = user.Id,
        CountryCode = user.CountryCode,
        UiLanguage = user.Language.Code(),
        PhoneNumber = user.PhoneNumber?.Value,
        Version = user.Version,
    };

    public static UserRegistrationRecord ToRecord(Guid userId, UserRegistration registration) => new()
    {
        UserId = userId,
        TermsVersion = registration.TermsVersion,
        TermsAcceptedAt = registration.TermsAcceptedAt,
        ReferralCode = registration.ReferralCode,
    };
}