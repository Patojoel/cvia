using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.DebitReservedCredits;

/// <summary>UC-025 : la tâche a réussi, sa réservation devient un débit définitif.</summary>
public sealed record DebitReservedCreditsCommand(Guid UserId, Guid ReservationId) : ICommand<DebitReservedCreditsResponse>, IRetriedOnConcurrencyConflict;