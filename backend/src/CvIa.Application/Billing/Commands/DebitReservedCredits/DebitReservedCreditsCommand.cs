using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.DebitReservedCredits;

/// <summary>
/// UC-025 : la tâche a réussi, sa réservation devient un débit définitif. <paramref name="Price"/> : le prix final s'il est plus petit que
/// les crédits réservés (UC-112 R2) ; le reste est rendu.
/// </summary>
public sealed record DebitReservedCreditsCommand(Guid UserId, Guid ReservationId, int? Price = null) : ICommand<DebitReservedCreditsResponse>, IRetriedOnConcurrencyConflict;