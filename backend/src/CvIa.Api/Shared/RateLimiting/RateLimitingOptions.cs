using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Shared.RateLimiting;

/// <summary>Section <c>RateLimiting</c> : filets par adresse IP (le comptage fin par numéro et appareil est en base).</summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>Demandes de code OTP par IP et par heure : filet contre le SMS pumping.</summary>
    [Range(1, 10_000)]
    public int OtpRequestsPerIpPerHour { get; set; } = 30;

    /// <summary>Vérification du code et connexion Google, par IP et par minute.</summary>
    [Range(1, 10_000)]
    public int AuthRequestsPerIpPerMinute { get; set; } = 30;

    /// <summary>Renouvellement et déconnexion, par jeton de renouvellement (empreinte du cookie) et par minute.</summary>
    [Range(1, 10_000)]
    public int SessionRequestsPerTokenPerMinute { get; set; } = 10;

    /// <summary>Renouvellement et déconnexion, filet large par IP et par minute : il couvre les appels sans cookie ou à cookie changeant.</summary>
    [Range(1, 100_000)]
    public int SessionRequestsPerIpPerMinute { get; set; } = 300;

    /// <summary>Ajouts d'e-mail (envoi du lien de confirmation) par compte et par heure (UC-008 A6). Compte les requêtes, par instance.</summary>
    [Range(1, 1_000)]
    public int EmailConfirmationsPerUserPerHour { get; set; } = 3;

    /// <summary>Paiements lancés par compte et par heure (UC-023). Un rejeu de clé compte aussi.</summary>
    [Range(1, 1_000)]
    public int PaymentsPerUserPerHour { get; set; } = 10;

    /// <summary>Webhooks de paiement par IP et par minute : filet devant la vérification de signature.</summary>
    [Range(1, 100_000)]
    public int PaymentWebhooksPerIpPerMinute { get; set; } = 120;
}