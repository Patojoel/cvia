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
    private PhoneNumber? _phoneNumber;
    private readonly UserRegistration? _registration;
    private UserEmail? _email;
    private EmailConfirmation? _emailConfirmation;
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

    private User(
        Guid id,
        string countryCode,
        UiLanguage language,
        PhoneNumber? phoneNumber,
        int version,
        UserEmail? email,
        EmailConfirmation? emailConfirmation)
        : base(id, version)
    {
        _countryCode = countryCode;
        Language = language;
        _phoneNumber = phoneNumber;
        _email = email;
        _emailConfirmation = emailConfirmation;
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
        user.Record(new PhoneNumberVerified(id, Convert.ToBase64String(fingerprint.ToBytes()), countryCode, now));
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

    /// <summary>UC-009 C2 : un lien vaut 24 h.</summary>
    public static readonly TimeSpan EmailLinkLifetime = TimeSpan.FromHours(24);

    /// <summary>
    /// UC-008 : garde l'adresse non vérifiée et son lien ; remplace l'adresse et le lien en attente (A5). Refuse si le compte a déjà
    /// un e-mail vérifié (A3) ou si l'adresse est mal formée (A2). Que l'adresse soit prise ailleurs (A4) se contrôle par le dépôt.
    /// </summary>
    public void RequestEmailConfirmation(string address, byte[] tokenHash, DateTimeOffset now)
    {
        if (_email?.VerifiedAt is not null)
        {
            throw new EmailAlreadyVerified();
        }

        var normalized = EmailAddress.Normalize(address);
        _email = new UserEmail(normalized, null);
        _emailConfirmation = new EmailConfirmation(tokenHash, now, now + EmailLinkLifetime);
    }

    /// <summary>UC-009 : vérifie l'adresse en attente et épuise le lien (C2, C4). Échu dès 24 h.</summary>
    public void ConfirmEmail(DateTimeOffset now)
    {
        if (_emailConfirmation is null || _email is null)
        {
            throw new EmailLinkInvalid();
        }

        if (now >= _emailConfirmation.ExpiresAt)
        {
            throw new EmailLinkExpired();
        }

        _email = _email with { VerifiedAt = now };
        _emailConfirmation = null;
    }

    /// <summary>UC-012 R1 : seul un compte sans numéro peut en ajouter un.</summary>
    public void EnsureCanAddPhoneNumber()
    {
        if (_phoneNumber is not null)
        {
            throw new PhoneNumberAlreadySet();
        }
    }

    /// <summary>
    /// UC-012 : le numéro prouvé par le code devient celui du compte et annonce <see cref="PhoneNumberVerified"/> (R8).
    /// Le même numéro, rejoué, ne change rien et renvoie <c>false</c> (R12) ; un autre numéro est refusé (R1). Le pays ne change pas.
    /// </summary>
    public bool AddVerifiedPhoneNumber(PhoneNumber phoneNumber, PhoneNumberFingerprint fingerprint, DateTimeOffset now)
    {
        if (_phoneNumber == phoneNumber)
        {
            return false;
        }

        EnsureCanAddPhoneNumber();
        _phoneNumber = phoneNumber;
        Record(new PhoneNumberVerified(Id, Convert.ToBase64String(fingerprint.ToBytes()), _countryCode, now));
        return true;
    }

    public static User Restore(
        Guid id,
        string countryCode,
        UiLanguage language,
        PhoneNumber? phoneNumber,
        int version,
        UserEmail? email = null,
        EmailConfirmation? emailConfirmation = null) =>
        new(id, countryCode, language, phoneNumber, version, email, emailConfirmation);

    public UserSnapshot ToSnapshot() => new(Id, _countryCode, Language, _phoneNumber, _registration, Version, _email, _google, _emailConfirmation);
}