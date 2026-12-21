using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Identity.Requests;

/// <summary>Confirmation de l'e-mail par le lien reçu.</summary>
public sealed record ConfirmEmailRequest
{
    /// <summary>Le jeton du paramètre <c>token</c> du lien.</summary>
    [Required]
    [MaxLength(128)]
    public required string Token { get; init; }
}