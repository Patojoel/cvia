using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-023 R8 : message de fournisseur mal signé ou illisible ; rien n'est changé.</summary>
public sealed class PaymentWebhookInvalid() : UnauthenticatedError("PAYMENT_WEBHOOK_INVALID", "Message de paiement refusé.");