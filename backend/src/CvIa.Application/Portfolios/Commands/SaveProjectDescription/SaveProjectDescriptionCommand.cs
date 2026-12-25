using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Commands.SaveProjectDescription;

/// <summary>Le résultat de la tâche <c>portfolio.describe</c>, déjà vérifié.</summary>
public sealed record SaveProjectDescriptionCommand(Guid UserId, Guid DescriptionId, Guid JobId, string Text) : ICommand<SaveProjectDescriptionResponse>, IRetriedOnConcurrencyConflict;