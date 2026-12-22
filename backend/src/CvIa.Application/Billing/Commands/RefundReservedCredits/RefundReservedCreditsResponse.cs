namespace CvIa.Application.Billing.Commands.RefundReservedCredits;

/// <summary><paramref name="IsRefunded"/> est faux si la réservation était déjà rendue (R6).</summary>
public sealed record RefundReservedCreditsResponse(Guid ReservationId, bool IsRefunded, int Balance);