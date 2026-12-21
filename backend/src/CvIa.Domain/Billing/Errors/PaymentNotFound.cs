using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>Paiement absent, d'un autre compte ou d'un autre fournisseur : la réponse ne dit pas lequel.</summary>
public sealed class PaymentNotFound() : NotFoundError("PAYMENT_NOT_FOUND", "Ce paiement n'existe pas.");