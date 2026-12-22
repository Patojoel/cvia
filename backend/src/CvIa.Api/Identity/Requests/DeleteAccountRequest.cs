using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Identity.Requests;

/// <summary>Confirmation de la suppression du compte connecté (UC-010) par le code reçu.</summary>
public sealed record DeleteAccountRequest
{
    /// <summary>Le code à six chiffres.</summary>
    [Required]
    [RegularExpression("^[0-9]{6}$")]
    public required string Code { get; init; }
}