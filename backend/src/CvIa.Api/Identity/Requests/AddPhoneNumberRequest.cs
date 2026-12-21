using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Identity.Requests;

/// <summary>Saisie du code d'ajout (UC-012) : le numéro devient celui du compte connecté.</summary>
public sealed record AddPhoneNumberRequest
{
    /// <summary>Numéro complet au format E.164 (ex. +237612345678), celui de la demande de code.</summary>
    [Required]
    [RegularExpression(@"^\+[1-9][0-9]{6,14}$")]
    public required string PhoneNumber { get; init; }

    /// <summary>Le code à six chiffres.</summary>
    [Required]
    [RegularExpression("^[0-9]{6}$")]
    public required string Code { get; init; }
}