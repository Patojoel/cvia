using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Identity.Requests;

/// <summary>Demande du code d'ajout d'un numéro par un compte connecté sans numéro (UC-012). Le message part dans la langue du compte.</summary>
public sealed record RequestPhoneNumberCodeRequest
{
    /// <summary>Code ISO 3166-1 alpha-2 du pays de l'indicatif, en majuscules (ex. CM). Le pays du compte ne change pas.</summary>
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
}