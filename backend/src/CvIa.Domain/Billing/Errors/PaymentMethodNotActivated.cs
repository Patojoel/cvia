using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-115 R1 : l'agrégateur n'a pas activé cet opérateur sur notre compte ; l'ouvrir ferait échouer tous les paiements.</summary>
public sealed class PaymentMethodNotActivated() : BusinessRuleViolation(
    "PAYMENT_METHOD_NOT_ACTIVATED", "Le service de paiement n'a pas encore activé cet opérateur. Demandez-lui de l'activer, puis réessayez.");