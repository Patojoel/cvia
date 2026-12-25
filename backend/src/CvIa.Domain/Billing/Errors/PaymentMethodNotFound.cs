using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-080 R1.</summary>
public sealed class PaymentMethodNotFound() : NotFoundError("PAYMENT_METHOD_NOT_FOUND", "Ce moyen de paiement n'existe pas dans ce pays.");