namespace CvIa.Application.Identity.Commands.ConfirmEmail;

/// <summary>Résultat de la confirmation.</summary>
/// <param name="UserId">Le compte dont l'e-mail est vérifié.</param>
/// <param name="Email">L'adresse vérifiée.</param>
public sealed record ConfirmEmailResponse(Guid UserId, string Email);