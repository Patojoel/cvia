using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Shared.RateLimiting;

/// <summary>Section <c>RateLimiting</c> : filets par adresse IP (le comptage fin par numéro et appareil est en base).</summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>Demandes de code OTP par IP et par heure : filet contre le SMS pumping.</summary>
    [Range(1, 10_000)]
    public int OtpRequestsPerIpPerHour { get; set; } = 30;

    /// <summary>UC-111 : demandes de code par IP sur 24 heures, en plus de la limite par heure.</summary>
    [Range(1, 100_000)]
    public int OtpRequestsPerIpPerDay { get; set; } = 300;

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

    /// <summary>Recherches d'offres par compte et par heure (UC-096 ; la limite de 10 par jour est dans le domaine).</summary>
    [Range(1, 10_000)]
    public int JobSearchesPerUserPerHour { get; set; } = 20;

    /// <summary>UC-121 R14 : le compte gratuit des offres de notre base, par personne et par heure.</summary>
    [Range(1, 10_000)]
    public int JobSearchCountsPerUserPerHour { get; set; } = 60;

    /// <summary>UC-068 : comparaisons gratuites d'une offre au CV, par compte et par heure (chacune est un appel IA).</summary>
    [Range(1, 1_000)]
    public int OfferComparisonsPerUserPerHour { get; set; } = 30;

    /// <summary>UC-094 et UC-095 : scores demandés par compte et par heure (filet ; la règle métier est de 20 calculs par genre sur 24 h).</summary>
    [Range(1, 1_000)]
    public int CvScoresPerUserPerHour { get; set; } = 60;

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

    /// <summary>UC-040, UC-101 : images envoyées en même temps par un compte ; le téléphone les envoie une par une.</summary>
    [Range(1, 100)]
    public int ImageUploadsAtOncePerUser { get; set; } = 2;

    /// <summary>UC-101 : lectures de ses images de portfolio par compte et par minute (un portfolio plein en a 60).</summary>
    [Range(1, 100_000)]
    public int MyImagesPerUserPerMinute { get; set; } = 600;

    /// <summary>UC-096 : lectures de ses recherches par compte et par minute (l'écran relit toutes les 2 secondes pendant une recherche).</summary>
    [Range(1, 10_000)]
    public int JobSearchReadsPerUserPerMinute { get; set; } = 120;

    /// <summary>UC-113 : lectures et retraits du tableau « Mes offres » par compte et par minute (chaque lecture réunit six tables).</summary>
    [Range(1, 10_000)]
    public int MyOffersPerUserPerMinute { get; set; } = 60;

    /// <summary>UC-021 R9, UC-105 : lectures de l'historique des crédits et des filleuls par compte et par minute (chaque lecture compte tout).</summary>
    [Range(1, 10_000)]
    public int MyHistoriesPerUserPerMinute { get; set; } = 60;

    /// <summary>UC-090, UC-092 : candidatures et relances notées par compte et par heure.</summary>
    [Range(1, 1_000)]
    public int ApplicationsPerUserPerHour { get; set; } = 30;

    /// <summary>UC-107 : exports de ses données par compte et par heure (chacun lit toutes les tables du compte).</summary>
    [Range(1, 1_000)]
    public int DataExportsPerUserPerHour { get; set; } = 5;

    /// <summary>UC-110 : adresses de site vérifiées par compte et par heure (une par frappe posée ; borne l'énumération des adresses prises).</summary>
    [Range(1, 10_000)]
    public int SiteAddressChecksPerUserPerHour { get; set; } = 300;

    /// <summary>UC-100 : pages publiques lues par IP et par minute. Large : un opérateur mobile met beaucoup de téléphones derrière une IP.</summary>
    [Range(1, 100_000)]
    public int PublicPagesPerIpPerMinute { get; set; } = 120;

    /// <summary>UC-101 : images des pages publiques par IP et par minute (un portfolio plein en a 60).</summary>
    [Range(1, 100_000)]
    public int PublicImagesPerIpPerMinute { get; set; } = 600;

    /// <summary>UC-100 : PDF téléchargés depuis une page publique, par IP et par heure (chaque rendu coûte du calcul).</summary>
    [Range(1, 100_000)]
    public int PublicFilesPerIpPerHour { get; set; } = 60;

    /// <summary>UC-072 : requêtes de l'espace d'administration par admin et par minute.</summary>
    [Range(1, 10_000)]
    public int AdminRequestsPerUserPerMinute { get; set; } = 120;

    /// <summary>UC-074 : recherches de compte par admin et par minute, en plus de la limite de l'espace.</summary>
    [Range(1, 10_000)]
    public int AdminSearchesPerUserPerMinute { get; set; } = 30;
}