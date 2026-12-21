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

    public static UserEmailRecord ToRecord(Guid userId, UserEmail email) => new()
    {
        UserId = userId,
        Email = email.Address,
        VerifiedAt = email.VerifiedAt,
    };

    public static UserEmailConfirmationRecord ToRecord(Guid userId, EmailConfirmation confirmation) => new()
    {
        UserId = userId,
        TokenHash = confirmation.TokenHash,
        SentAt = confirmation.SentAt,
        ExpiresAt = confirmation.ExpiresAt,
    };

    public static UserGoogleIdentityRecord ToRecord(Guid userId, GoogleLink link) => new()
    {
        UserId = userId,
        GoogleId = link.GoogleId,
        LinkedAt = link.LinkedAt,
    };
}