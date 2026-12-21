using CvIa.Domain.Identity.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Identity;

/// <summary>
/// Le compte. Un compte a un numéro (UC-003) ou un identifiant Google (UC-004), au moins l'un des deux.
/// Une connexion qui ne crée rien ne modifie rien et n'enregistre aucun événement (UC-003 R9, R10 ; UC-004 R6).
/// </summary>
public sealed class User : AggregateRoot
{
    private readonly string _countryCode;
    private readonly PhoneNumber? _phoneNumber;
    private readonly UserRegistration? _registration;
    private readonly UserEmail? _email;
    private readonly GoogleLink? _google;

    private User(
        Guid id,
        string countryCode,
        UiLanguage language,
        PhoneNumber? phoneNumber,
        UserRegistration registration,
        UserEmail? email = null,
        GoogleLink? google = null)
        : base(id)
    {
        _countryCode = countryCode;
        Language = language;
        _phoneNumber = phoneNumber;
        _registration = registration;
        _email = email;
        _google = google;
    }

    private User(Guid id, string countryCode, UiLanguage language, PhoneNumber? phoneNumber, int version)
        : base(id, version)
    {
        _countryCode = countryCode;
        Language = language;
        _phoneNumber = phoneNumber;
    }

    public UiLanguage Language { get; private set; }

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

    /// <summary>Compte créé par Google (UC-004) : sans numéro, avec l'e-mail que Google a vérifié. N'émet que <see cref="UserRegistered"/>.</summary>
    public static User RegisterWithGoogle(
        Guid id,
        GoogleIdentity identity,
        string countryCode,
        UiLanguage language,
        Consent consent,
        string? referralCode,
        DateTimeOffset now)
    {
        if (!identity.EmailIsVerified)
        {
            throw new GoogleEmailNotVerified();
        }

        var user = new User(
            id,
            countryCode,
            language,
            phoneNumber: null,
            new UserRegistration(consent.TermsVersion, consent.AcceptedAt, referralCode),
            new UserEmail(identity.NormalizedEmail, now),
            new GoogleLink(identity.GoogleId, now));
        user.Record(new UserRegistered(id, countryCode, language.Code(), "google", referralCode, now));
        return user;
    }

    /// <summary>UC-007a : la langue choisie devient celle du compte (R5). La même langue ne change rien et renvoie <c>false</c> (R3).</summary>
    public bool ChangeUiLanguage(UiLanguage language)
    {
        if (language == Language)
        {
            return false;
        }

        Language = language;
        return true;
    }

    public static User Restore(Guid id, string countryCode, UiLanguage language, PhoneNumber? phoneNumber, int version) =>
        new(id, countryCode, language, phoneNumber, version);

    public UserSnapshot ToSnapshot() => new(Id, _countryCode, Language, _phoneNumber, _registration, Version, _email, _google);
}