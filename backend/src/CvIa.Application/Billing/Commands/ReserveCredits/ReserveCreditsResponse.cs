namespace CvIa.Application.Billing.Commands.ReserveCredits;

/// <summary>La réservation faite (ou celle déjà faite pour la même tâche) et le solde qui reste.</summary>
public sealed record ReserveCreditsResponse(Guid ReservationId, int Credits, int Balance);