using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Billing.Requests;

/// <summary>Payer un pack de crédits par Mobile Money (UC-023). Le prix n'est jamais envoyé : il est relu en base.</summary>
public sealed record StartPaymentRequest
{
    /// <summary>Le pack choisi, parmi ceux du pays du compte.</summary>
    [Required]
    public required Guid PackId { get; init; }

    /// <summary>Moyen de paiement : mtn_momo ou orange_money.</summary>
    [Required]
    [RegularExpression("^(mtn_momo|orange_money)$")]
    public required string Method { get; init; }

    /// <summary>Le numéro qui paie, sans indicatif (ex. 699887766). Prérempli avec celui du compte, modifiable.</summary>
    [Required]
    [RegularExpression("^[0-9]{6,15}$")]
    public required string PayerNationalNumber { get; init; }
}