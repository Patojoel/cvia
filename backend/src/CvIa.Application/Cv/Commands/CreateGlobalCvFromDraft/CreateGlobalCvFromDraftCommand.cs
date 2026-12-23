using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.CreateGlobalCvFromDraft;

/// <summary>
/// UC-031 : résultat de la tâche <c>cv.compose</c>, envoyé par son exécuteur. Sans <paramref name="JobId"/> (UC-063), la tâche continue
/// (adaptation à l'offre) et n'est pas terminée ici.
/// </summary>
public sealed record CreateGlobalCvFromDraftCommand(Guid UserId, Guid? JobId, CvDocument Document) : ICommand<CreateGlobalCvFromDraftResponse>;