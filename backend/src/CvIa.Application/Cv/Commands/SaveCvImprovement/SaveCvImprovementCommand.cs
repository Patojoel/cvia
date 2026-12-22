using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveCvImprovement;

/// <summary>UC-047 : résultat de la tâche <c>cv.improve</c>, envoyé par son exécuteur.</summary>
public sealed record SaveCvImprovementCommand(Guid UserId, Guid JobId, IReadOnlyList<CvSection> Sections, IReadOnlyList<CvDocument> Proposals)
    : ICommand<SaveCvImprovementResponse>;