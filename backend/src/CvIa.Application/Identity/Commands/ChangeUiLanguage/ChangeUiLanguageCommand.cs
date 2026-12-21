using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Commands.ChangeUiLanguage;

/// <summary>Changement de la langue du compte connecté (UC-007a). Rejouée une fois sur conflit de version : le dernier reçu l'emporte (R8).</summary>
/// <param name="UserId">Le compte de la session, lu dans le jeton.</param>
/// <param name="Language">La langue choisie.</param>
public sealed record ChangeUiLanguageCommand(Guid UserId, UiLanguage Language)
    : ICommand<ChangeUiLanguageResponse>, IRetriedOnConcurrencyConflict;