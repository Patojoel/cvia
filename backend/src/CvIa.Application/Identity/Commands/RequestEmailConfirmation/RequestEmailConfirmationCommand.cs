using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.RequestEmailConfirmation;

/// <summary>UC-008 : ajouter un e-mail au compte connecté et lui envoyer le lien de confirmation. Pas de rejeu automatique : il renverrait l'e-mail.</summary>
/// <param name="UserId">Le compte de la session, lu dans le jeton.</param>
/// <param name="Email">L'adresse saisie, pas encore normalisée.</param>
public sealed record RequestEmailConfirmationCommand(Guid UserId, string Email) : ICommand<RequestEmailConfirmationResponse>
{
    public override string ToString() => $"RequestEmailConfirmationCommand {{ UserId = {UserId} }}";
}