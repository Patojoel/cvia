using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.RefundReservedCredits;

/// <summary>UC-025 : la tâche a échoué, ses crédits réservés reviennent au compte.</summary>
public sealed record RefundReservedCreditsCommand(Guid UserId, Guid ReservationId) : ICommand<RefundReservedCreditsResponse>, IRetriedOnConcurrencyConflict;