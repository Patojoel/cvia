namespace CvIa.Application.Identity.Commands.RequestEmailConfirmation;

/// <summary>Résultat de l'ajout d'un e-mail.</summary>
/// <param name="UserId">Le compte.</param>
/// <param name="Email">L'adresse normalisée, en attente de confirmation.</param>
/// <param name="LinkExpiresAt">Quand le lien envoyé cesse de marcher.</param>
public sealed record RequestEmailConfirmationResponse(Guid UserId, string Email, DateTimeOffset LinkExpiresAt);