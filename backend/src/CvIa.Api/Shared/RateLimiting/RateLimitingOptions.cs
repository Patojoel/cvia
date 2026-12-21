using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Shared.RateLimiting;

/// <summary>Section <c>RateLimiting</c> : filets par adresse IP (le comptage fin par numéro et appareil est en base).</summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>Demandes de code OTP par IP et par heure : filet contre le SMS pumping.</summary>
    [Range(1, 10_000)]
    public int OtpRequestsPerIpPerHour { get; set; } = 30;

    /// <summary>Vérification, Google et renouvellement de session par IP et par minute.</summary>
    [Range(1, 10_000)]
    public int AuthRequestsPerIpPerMinute { get; set; } = 30;
}