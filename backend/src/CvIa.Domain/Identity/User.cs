using CvIa.Domain.Shared;

namespace CvIa.Domain.Identity;

/// <summary>
/// Le compte. Un compte a un numéro (UC-003) ou, plus tard, un identifiant Google (UC-004).
/// Une connexion qui ne crée rien ne modifie rien et n'enregistre aucun événement (UC-003 R9, R10).
/// </summary>
public sealed class User : AggregateRoot
{
    private readonly string _countryCode;
    private readonly PhoneNumber? _phoneNumber;
    private readonly UserRegistration? _registration;

    private User(Guid id, string countryCode, UiLanguage language, PhoneNumber? phoneNumber, UserRegistration? registration)
        : base(id)
    {
        _countryCode = countryCode;
        Language = language;
        _phoneNumber = phoneNumber;
        _registration = registration;
    }

    private User(Guid id, string countryCode, UiLanguage language, PhoneNumber? phoneNumber, int version)
        : base(id, version)
    {
        _countryCode = countryCode;
        Language = language;
        _phoneNumber = phoneNumber;
    }

    public UiLanguage Language { get; }

    public static User RegisterWithPhone(
        Guid id,
        PhoneNumber phoneNumber,
        PhoneNumberFingerprint fingerprint,
        string countryCode,
        UiLanguage language,
        Consent consent,
        string? referralCode,
        DateTimeOffset now)
    {
        var user = new User(id, countryCode, language, phoneNumber, new UserRegistration(consent.TermsVersion, consent.AcceptedAt, referralCode));
        user.Record(new UserRegistered(id, countryCode, language.Code(), "phone", referralCode, now));
        user.Record(new PhoneNumberVerified(id, Convert.ToBase64String(fingerprint.ToBytes()), now));
        return user;
    }

    public static User Restore(Guid id, string countryCode, UiLanguage language, PhoneNumber? phoneNumber, int version) =>
        new(id, countryCode, language, phoneNumber, version);

    public UserSnapshot ToSnapshot() => new(Id, _countryCode, Language, _phoneNumber, _registration, Version);
}