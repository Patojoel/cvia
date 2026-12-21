using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Identity.Requests;

/// <summary>Ajout d'un e-mail au compte connecté. Le compte est celui du jeton : aucun identifiant n'est accepté.</summary>
public sealed record RequestEmailConfirmationRequest
{
    /// <summary>L'adresse e-mail à confirmer (254 caractères au plus) ; elle est gardée en minuscules.</summary>
    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public required string Email { get; init; }
}