namespace CvIa.Application.Billing.Commands.SpendCredits;

/// <summary>La réservation débitée et le solde qui reste.</summary>
public sealed record SpendCreditsResponse(Guid ReservationId, int Balance);