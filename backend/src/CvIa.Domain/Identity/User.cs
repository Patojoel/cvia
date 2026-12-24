using CvIa.Domain.Identity.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Identity;

/// <summary>
/// Le compte. Un compte a un numéro (UC-003) ou un identifiant Google (UC-004), au moins l'un des deux.
/// Une connexion qui ne crée rien ne modifie rien et n'enregistre aucun événement (UC-003 R9, R10 ; UC-004 R6).
/// </summary>
public sealed class User : AggregateRoot
{
    private string _countryCode;
    private PhoneNumber? _phoneNumber;
    private readonly UserRegistration? _registration;
    private UserEmail? _email;
    private EmailConfirmation? _emailConfirmation;
    private GoogleLink? _google;
    private UserDeletion? _deletion;
    private DateTimeOffset? _lastCountryChangeAt;
    private AdminRole? _adminRole;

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
        EmailConfirmation? emailConfirmation,
        GoogleLink? google,
        UserDeletion? deletion,
        DateTimeOffset? lastCountryChangeAt,
        AdminRole? adminRole)
        : base(id, version)
    {
        _countryCode = countryCode;
        Language = language;
        _phoneNumber = phoneNumber;
        _email = email;
        _emailConfirmation = emailConfirmation;
        _google = google;
        _deletion = deletion;
        _lastCountryChangeAt = lastCountryChangeAt;
        _adminRole = adminRole;
    }

    /// <summary>UC-011 : un compte dont la suppression est demandée est effacé 30 jours plus tard.</summary>
    public static readonly TimeSpan DeletionGracePeriod = TimeSpan.FromDays(30);

    /// <summary>UC-007b R4 : un changement de pays au plus tous les 30 jours.</summary>
    public static readonly TimeSpan CountryChangeInterval = TimeSpan.FromDays(30);

    public string CountryCode => _countryCode;

    public bool HasPhoneNumber => _phoneNumber is not null;

    /// <summary>UC-010 : la suppression est demandée ; le compte est bloqué.</summary>
    public bool IsBeingDeleted => _deletion is not null;

    public PhoneNumber? PhoneNumber => _phoneNumber;

    public bool IsAdmin => _adminRole is not null;

    /// <summary>Vrai si la suppression vient d'être demandée pendant ce chargement : le repository l'insère.</summary>
    public bool IsDeletionNewlyRequested { get; private set; }

    /// <summary>Vrai si Google vient d'être lié pendant ce chargement : le repository insère le lien.</summary>
    public bool IsGoogleNewlyLinked { get; private set; }

    /// <summary>Le changement de pays fait pendant ce chargement, à insérer ; <c>null</c> sinon.</summary>
    public CountryChange? NewCountryChange { get; private set; }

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

    /// <summary>UC-010 R5 : un compte en cours de suppression ne se connecte plus, ne renouvelle plus sa session et n'agit plus.</summary>
    public void EnsureNotBeingDeleted()
    {
        if (_deletion is not null)
        {
            throw new AccountDeletionPending();
        }
    }

    /// <summary>UC-010 R2 : un compte avec un numéro confirme par un code ; sans numéro, par Google.</summary>
    public PhoneNumber EnsureCanConfirmDeletionByCode()
    {
        EnsureNotBeingDeleted();
        return _phoneNumber ?? throw new DeletionRequiresGoogle();
    }

    /// <summary>UC-010 R2 : la confirmation Google doit venir du compte Google lié à ce compte.</summary>
    public void EnsureGoogleConfirms(GoogleIdentity identity)
    {
        ArgumentNullException.ThrowIfNull(identity);
        EnsureNotBeingDeleted();
        if (_google is null || _google.GoogleId != identity.GoogleId)
        {
            throw new GoogleAccountMismatch();
        }
    }

    /// <summary>
    /// UC-010 : la suppression est demandée, confirmée par <paramref name="confirmedBy"/> (<c>sms</c> ou <c>google</c>). Sans retour (R4) ;
    /// déjà demandée : <see cref="AccountDeletionPending"/>.
    /// </summary>
    public void RequestDeletion(string confirmedBy, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(confirmedBy);
        EnsureNotBeingDeleted();
        _deletion = new UserDeletion(now, confirmedBy);
        IsDeletionNewlyRequested = true;
    }

    /// <summary>
    /// UC-013 : lie le compte Google vérifié (R1). Le même déjà lié ne change rien et renvoie <c>false</c> ; un autre : refusé (R2).
    /// Qu'un autre compte l'ait déjà se contrôle par le dépôt (R3).
    /// </summary>
    public bool LinkGoogle(GoogleIdentity identity, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(identity);
        EnsureNotBeingDeleted();
        if (_google is not null)
        {
            return _google.GoogleId == identity.GoogleId ? false : throw new GoogleAlreadyLinked();
        }

        if (!identity.EmailIsVerified)
        {
            throw new GoogleEmailNotVerified();
        }

        _google = new GoogleLink(identity.GoogleId, now);
        IsGoogleNewlyLinked = true;
        return true;
    }

    /// <summary>
    /// UC-007b : le compte passe au pays <paramref name="country"/>, actif (R1). Le même pays ne change rien et renvoie <c>false</c> (R2).
    /// Un changement au plus tous les 30 jours (R4). Le numéro et le solde restent (R5) ; packs, prix et moyens de paiement suivent le pays.
    /// </summary>
    public bool ChangeCountry(Country country, Guid changeId, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(country);
        EnsureNotBeingDeleted();
        country.EnsureAvailable();
        if (country.Code == _countryCode)
        {
            return false;
        }

        if (_lastCountryChangeAt is { } last && now < last + CountryChangeInterval)
        {
            throw new CountryChangeTooSoon();
        }

        NewCountryChange = new CountryChange(changeId, _countryCode, country.Code, now);
        _countryCode = country.Code;
        _lastCountryChangeAt = now;
        return true;
    }

    /// <summary>
    /// UC-070 : accorde le rôle à un compte au numéro vérifié (R2 : un numéro n'est gardé qu'après son code) qui n'est pas en cours de
    /// suppression (R3). Déjà admin : rien, <c>false</c> (R4).
    /// </summary>
    public bool GrantAdminRole(Guid? actorId, DateTimeOffset now)
    {
        EnsureNotBeingDeleted();
        if (_phoneNumber is null)
        {
            throw new AdminRequiresVerifiedPhone();
        }

        if (_adminRole is not null)
        {
            return false;
        }

        _adminRole = new AdminRole(now);
        Record(new AdminRoleGranted(Id, actorId, now));
        return true;
    }

    /// <summary>UC-071 : retire le rôle ; le compte reste un compte candidat (R2). Sans rôle : rien, <c>false</c> (R3).</summary>
    public bool RevokeAdminRole(Guid? actorId, DateTimeOffset now)
    {
        if (_adminRole is null)
        {
            return false;
        }

        _adminRole = null;
        Record(new AdminRoleRevoked(Id, actorId, now));
        return true;
    }

    /// <summary>UC-011 R1 : la suppression a été demandée il y a au moins 30 jours.</summary>
    public bool IsDueForPurge(DateTimeOffset now) => _deletion is { } deletion && now >= deletion.RequestedAt + DeletionGracePeriod;

    public static User Restore(
        Guid id,
        string countryCode,
        UiLanguage language,
        PhoneNumber? phoneNumber,
        int version,
        UserEmail? email = null,
        EmailConfirmation? emailConfirmation = null,
        GoogleLink? google = null,
        UserDeletion? deletion = null,
        DateTimeOffset? lastCountryChangeAt = null,
        AdminRole? adminRole = null) =>
        new(id, countryCode, language, phoneNumber, version, email, emailConfirmation, google, deletion, lastCountryChangeAt, adminRole);

    public UserSnapshot ToSnapshot() =>
        new(Id, _countryCode, Language, _phoneNumber, _registration, Version, _email, _google, _emailConfirmation, _deletion, _adminRole);
}