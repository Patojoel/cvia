using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Billing.Requests;

/// <summary>
/// Payer un pack de crédits par Mobile Money (UC-023). Le montant débité est relu en base ; <see cref="Credits"/> et
/// <see cref="PriceMinor"/> disent ce que le candidat a vu, pour refuser un pack qui vient de changer (UC-078 R4).
/// </summary>
public sealed record StartPaymentRequest
{
    /// <summary>Le pack choisi, parmi ceux du pays du compte.</summary>
    [Required]
    public required Guid PackId { get; init; }

    /// <summary>Les crédits du pack, tels qu'affichés.</summary>
    [Range(1, int.MaxValue)]
    public required int Credits { get; init; }

    /// <summary>Le prix du pack, tel qu'affiché, dans la plus petite unité de la devise.</summary>
    [Range(1, long.MaxValue)]
    public required long PriceMinor { get; init; }

    /// <summary>Moyen de paiement : mtn_momo, orange_money, moov_money, wave ou free_money.</summary>
    [Required]
    [RegularExpression("^(mtn_momo|orange_money|moov_money|wave|free_money)$")]
    public required string Method { get; init; }

    /// <summary>Le numéro qui paie, sans indicatif (ex. 699887766). Prérempli avec celui du compte, modifiable.</summary>
    [Required]
    [RegularExpression("^[0-9]{6,15}$")]
    public required string PayerNationalNumber { get; init; }
}