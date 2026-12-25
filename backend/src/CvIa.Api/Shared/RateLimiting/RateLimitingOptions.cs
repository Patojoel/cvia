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

    /// <summary>Tâches IA payantes demandées (import, création du CV) par compte et par heure. Un rejeu de clé compte aussi.</summary>
    [Range(1, 1_000)]
    public int AiJobsPerUserPerHour { get; set; } = 10;

    /// <summary>UC-050 à UC-052 : offres envoyées à la lecture par compte et par heure (filet ; la règle métier est de 20 sur 24 h).</summary>
    [Range(1, 1_000)]
    public int JobOffersPerUserPerHour { get; set; } = 30;

    /// <summary>UC-068 : comparaisons gratuites d'une offre au CV, par compte et par heure (chacune est un appel IA).</summary>
    [Range(1, 1_000)]
    public int OfferComparisonsPerUserPerHour { get; set; } = 30;

    /// <summary>UC-093 : métiers cherchés par compte et par heure, gratuits ; un premier CV en demande rarement plus de cinq.</summary>
    [Range(1, 1_000)]
    public int JobChoicesPerUserPerHour { get; set; } = 20;

    /// <summary>Reformulations et transcriptions par compte et par heure : comprises dans le prix du parcours (UC-031 R5), donc bornées.</summary>
    [Range(1, 10_000)]
    public int AssistantRequestsPerUserPerHour { get; set; } = 60;

    /// <summary>UC-040 à UC-043 : envois de photo, aperçus et téléchargements par compte et par heure (chaque rendu coûte du calcul).</summary>
    [Range(1, 10_000)]
    public int DocumentRequestsPerUserPerHour { get; set; } = 200;

    /// <summary>UC-062 à UC-067 : modifications gratuites des CV adaptés et des lettres (chacune recalcule un score et écrit une version).</summary>
    [Range(1, 10_000)]
    public int CvEditsPerUserPerHour { get; set; } = 300;

    /// <summary>UC-090, UC-092 : candidatures et relances notées par compte et par heure.</summary>
    [Range(1, 1_000)]
    public int ApplicationsPerUserPerHour { get; set; } = 30;

    /// <summary>UC-072 : requêtes de l'espace d'administration par admin et par minute.</summary>
    [Range(1, 10_000)]
    public int AdminRequestsPerUserPerMinute { get; set; } = 120;
}