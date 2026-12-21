using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Identity.Requests;

/// <summary>Vérification du code reçu par SMS : connecte le visiteur, et crée son compte la première fois.</summary>
public sealed record SignInWithOtpRequest
{
    /// <summary>Numéro complet au format E.164 (ex. +237612345678).</summary>
    [Required]
    [RegularExpression(@"^\+[1-9][0-9]{6,14}$")]
    public required string PhoneNumber { get; init; }

    /// <summary>Le code à six chiffres.</summary>
    [Required]
    [RegularExpression("^[0-9]{6}$")]
    public required string Code { get; init; }

    /// <summary>Code de parrainage (lettres et chiffres, 32 au plus). Pris en compte à la création du compte seulement.</summary>
    [RegularExpression("^[A-Za-z0-9]{1,32}$")]
    public string? ReferralCode { get; init; }
}