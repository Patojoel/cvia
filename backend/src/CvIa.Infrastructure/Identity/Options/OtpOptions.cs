using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Identity.Options;

/// <summary>Section <c>Identity:Otp</c> : fournisseur d'envoi, durées et plafonds du code (UC-002, UC-003).</summary>
public sealed class OtpOptions
{
    public const string SectionName = "Identity:Otp";
    public const string SmtpSender = "Smtp";

    /// <summary>Fournisseur d'envoi. Seul <c>Smtp</c> existe (Mailpit) : il est refusé en Production.</summary>
    [Required]
    public string Sender { get; set; } = "";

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

    [Range(1, 1000)]
    public int MaxCodesPerDevice { get; set; } = 10;

    [Range(1, 20)]
    public int MaxAttempts { get; set; } = 3;

    [Range(1, 1440)]
    public int LockoutMinutes { get; set; } = 15;

    [Range(1, 3600)]
    public int VerificationReplaySeconds { get; set; } = 60;
}