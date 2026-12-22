using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveCvImport;

/// <summary>UC-034 : résultat de la tâche <c>cv.import</c>, envoyé par son exécuteur.</summary>
public sealed record SaveCvImportCommand(Guid UserId, Guid JobId, CvDocument Document) : ICommand<SaveCvImportResponse>;