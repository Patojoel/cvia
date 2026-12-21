namespace CvIa.Domain.Identity;

public sealed record UserSnapshot(
    Guid Id,
    string CountryCode,
    UiLanguage Language,
    PhoneNumber? PhoneNumber,
    UserRegistration? Registration,
    int Version);