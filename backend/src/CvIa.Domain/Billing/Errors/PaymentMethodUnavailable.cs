using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-023 R4 : ce moyen de paiement n'est pas ouvert dans le pays du compte.</summary>
public sealed class PaymentMethodUnavailable() : BusinessRuleViolation("PAYMENT_METHOD_UNAVAILABLE", "Ce moyen de paiement n'est pas disponible dans votre pays.");