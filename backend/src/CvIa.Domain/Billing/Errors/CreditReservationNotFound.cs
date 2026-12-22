using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-025 : réservation absente ou d'un autre compte.</summary>
public sealed class CreditReservationNotFound() : NotFoundError("CREDIT_RESERVATION_NOT_FOUND", "Réservation de crédits introuvable.");