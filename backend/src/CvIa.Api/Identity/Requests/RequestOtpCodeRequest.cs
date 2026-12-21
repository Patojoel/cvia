using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Identity.Requests;

/// <summary>Demande d'un code OTP par un visiteur non connecté.</summary>
public sealed record RequestOtpCodeRequest
{
    /// <summary>Code ISO 3166-1 alpha-2 du pays choisi, en majuscules (ex. CM).</summary>
    [Required]
    [RegularExpression("^[A-Z]{2}$")]
    public required string CountryCode { get; init; }

    /// <summary>Numéro national : chiffres seuls, sans indicatif ni espace.</summary>
    [Required]
    [RegularExpression("^[0-9]{4,15}$")]
    public required string NationalNumber { get; init; }

    /// <summary>Canal d'envoi : <c>sms</c> ou <c>whatsapp</c>.</summary>
    [Required]
    [RegularExpression("^(sms|whatsapp)$")]
    public required string Channel { get; init; }

    /// <summary>Langue du message : <c>fr</c> ou <c>en</c>.</summary>
    [Required]
    [RegularExpression("^(fr|en)$")]
    public required string UiLanguage { get; init; }

    /// <summary>Version des conditions acceptées. Absente ou périmée : refus 422 <c>TERMS_NOT_ACCEPTED</c>.</summary>
    [MaxLength(32)]
    public string? TermsVersion { get; init; }
}