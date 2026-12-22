using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.ExpireWelcomeBonus;

/// <summary>UC-024 : traiter l'échéance d'un lot de crédits offerts. Envoyée par la tâche du système, jamais par une route.</summary>
public sealed record ExpireWelcomeBonusCommand(Guid UserId, Guid LotId) : ICommand<ExpireWelcomeBonusResponse>, IRetriedOnConcurrencyConflict;