namespace CvIa.Infrastructure.Identity.Persistence;

internal sealed class UserRecord
{
    public Guid Id { get; set; }
    public string CountryCode { get; set; } = "";
    public string UiLanguage { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public int Version { get; set; }
}

internal sealed class UserRegistrationRecord
{
    public Guid UserId { get; set; }
    public string TermsVersion { get; set; } = "";
    public DateTimeOffset TermsAcceptedAt { get; set; }
    public string? ReferralCode { get; set; }
}

internal sealed class UserEmailRecord
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = "";
    public DateTimeOffset? VerifiedAt { get; set; }
}

internal sealed class UserGoogleIdentityRecord
{
    public Guid UserId { get; set; }
    public string GoogleId { get; set; } = "";
    public DateTimeOffset LinkedAt { get; set; }
}

/// <summary>UC-010 : la demande de suppression, insérée une fois. Sa présence bloque le compte ; UC-011 efface le compte 30 jours après.</summary>
internal sealed class UserDeletionRecord
{
    public Guid UserId { get; set; }
    public DateTimeOffset RequestedAt { get; set; }

    /// <summary>Comment la demande a été confirmée : <c>sms</c> ou <c>google</c>.</summary>
    public string ConfirmedBy { get; set; } = "";
}

/// <summary>UC-070 : la présence de la ligne fait l'admin ; le retrait la supprime (l'historique est au journal).</summary>
internal sealed class UserAdminRoleRecord
{
    public Guid UserId { get; set; }
    public DateTimeOffset GrantedAt { get; set; }
}

/// <summary>UC-007b : un changement de pays, inséré une fois.</summary>
internal sealed class UserCountryChangeRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string FromCountry { get; set; } = "";
    public string ToCountry { get; set; } = "";
    public DateTimeOffset ChangedAt { get; set; }
}

internal sealed class UserEmailConfirmationRecord
{
    public Guid UserId { get; set; }
    public byte[] TokenHash { get; set; } = [];
    public DateTimeOffset SentAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}