namespace CvIa.Domain.Identity;

public sealed record UserSnapshot(
    Guid Id,
    string CountryCode,
    UiLanguage Language,
    PhoneNumber? PhoneNumber,
    UserRegistration? Registration,
    int Version,
    UserEmail? Email = null,
    GoogleLink? Google = null,
    EmailConfirmation? EmailConfirmation = null,
    UserDeletion? Deletion = null,
    AdminRole? AdminRole = null);