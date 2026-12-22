namespace CvIa.Application.Billing.Commands.DebitReservedCredits;

/// <summary><paramref name="IsDebited"/> est faux si la réservation était déjà débitée (R6).</summary>
public sealed record DebitReservedCreditsResponse(Guid ReservationId, bool IsDebited);