using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-023 R6 : un paiement attend déjà sa confirmation.</summary>
public sealed class PaymentAlreadyPending() : ConflictError("PAYMENT_ALREADY_PENDING", "Un paiement attend déjà votre validation.");