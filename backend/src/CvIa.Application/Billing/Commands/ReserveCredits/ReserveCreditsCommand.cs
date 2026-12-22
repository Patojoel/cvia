using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.ReserveCredits;

/// <summary>UC-025 : mettre de côté <paramref name="Credits"/> crédits pour la tâche <paramref name="SourceId"/> (ex. une tâche IA).</summary>
public sealed record ReserveCreditsCommand(Guid UserId, Guid SourceId, int Credits) : ICommand<ReserveCreditsResponse>, IRetriedOnConcurrencyConflict;