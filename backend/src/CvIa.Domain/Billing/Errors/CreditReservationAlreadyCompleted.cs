using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-025 R6 : une réservation débitée ne se rend pas, une réservation rendue ne se débite pas.</summary>
public sealed class CreditReservationAlreadyCompleted() : ConflictError("CREDIT_RESERVATION_COMPLETED", "Cette réservation de crédits est déjà terminée.");