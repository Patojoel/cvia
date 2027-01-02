using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Identity.Options;

/// <summary>Section <c>Identity:Otp</c> : fournisseur d'envoi, durées et plafonds du code (UC-002, UC-003).</summary>
public sealed class OtpOptions
{
    public const string SectionName = "Identity:Otp";
    public const string SmtpSender = "Smtp";
    public const string WhatsAppSender = "WhatsApp";
    public const string ClosedSender = "Closed";
    public const int DefaultDailyBudget = 2000;

    /// <summary>
    /// <c>WhatsApp</c> (Meta Cloud API), <c>Closed</c> (aucun code ne part, seul Google connecte), ou <c>Smtp</c> (Mailpit) en Development
    /// et Test seulement.
    /// </summary>
    [Required]
    public string Sender { get; set; } = "";

    public WhatsAppOtpOptions WhatsApp { get; set; } = new();

    [Range(1, 3600)]
    public int CodeLifetimeSeconds { get; set; } = 300;

    [Range(1, 3600)]
    public int ResendDelaySeconds { get; set; } = 60;

    [Range(1, 1440)]
    public int WindowMinutes { get; set; } = 60;

    /// <summary>Plafond global de codes par numéro et par fenêtre, tous appareils confondus (UC-002 R6).</summary>
    [Range(1, 100)]
    public int MaxCodesPerNumber { get; set; } = 10;

    /// <summary>Plafond de codes par couple (numéro, appareil) et par fenêtre : un tiers ne peut pas épuiser celui du vrai appareil.</summary>
    [Range(1, 100)]
    public int MaxCodesPerNumberAndDevice { get; set; } = 5;

    /// <summary>
    /// Plafond de codes par numéro sur 24 heures (UC-111) : il borne le harcèlement d'un numéro. Un appareil qui a déjà confirmé ce numéro
    /// n'y est pas soumis et n'y compte pas, sinon il servirait à bloquer son titulaire.
    /// </summary>
    [Range(1, 1000)]
    public int MaxCodesPerNumberPerDay { get; set; } = 20;

    [Range(1, 1000)]
    public int MaxCodesPerDevice { get; set; } = 10;

    [Range(1, 20)]
    public int MaxAttempts { get; set; } = 3;

    [Range(1, 1440)]
    public int LockoutMinutes { get; set; } = 15;

    [Range(1, 3600)]
    public int VerificationReplaySeconds { get; set; } = 60;

    /// <summary>
    /// Plafond de codes envoyés par pays sur 24 heures glissantes (UC-111 R4) : il borne la facture et le quota du fournisseur.
    /// Obligatoire avec WhatsApp, car un compte neuf a un petit quota ; <see cref="DefaultDailyBudget"/> avec l'envoi simulé.
    /// </summary>
    [Range(1, 1_000_000)]
    public int? DailyBudgetPerCountry { get; set; }
}