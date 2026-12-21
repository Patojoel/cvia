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

/// <summary>Écrite par UC-004 (Google) ; ce lot ne fait que la lire pour <c>GET /me</c>.</summary>
internal sealed class UserEmailRecord
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = "";
    public DateTimeOffset? VerifiedAt { get; set; }
}

/// <summary>Écrite par UC-004 (Google) ; ce lot ne fait que la lire pour <c>GET /me</c>.</summary>
internal sealed class UserGoogleIdentityRecord
{
    public Guid UserId { get; set; }
    public string GoogleId { get; set; } = "";
    public DateTimeOffset LinkedAt { get; set; }
}