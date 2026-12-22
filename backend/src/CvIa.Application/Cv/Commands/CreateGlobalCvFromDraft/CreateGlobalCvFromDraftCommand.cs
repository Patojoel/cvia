using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.CreateGlobalCvFromDraft;

/// <summary>UC-031 : résultat de la tâche <c>cv.compose</c>, envoyé par son exécuteur.</summary>
public sealed record CreateGlobalCvFromDraftCommand(Guid UserId, Guid JobId, CvDocument Document) : ICommand<CreateGlobalCvFromDraftResponse>;