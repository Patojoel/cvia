using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-080 R3.</summary>
public sealed class LastPaymentMethodOpen() : BusinessRuleViolation("LAST_PAYMENT_METHOD_OPEN", "La recharge sera fermée dans ce pays. Confirmez pour continuer.");