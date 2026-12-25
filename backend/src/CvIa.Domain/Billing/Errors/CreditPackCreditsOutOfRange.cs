using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-077 R2 : de 1 à 1 000 crédits.</summary>
public sealed class CreditPackCreditsOutOfRange() : BusinessRuleViolation("CREDIT_PACK_CREDITS_OUT_OF_RANGE", "Un pack contient de 1 à 1 000 crédits.");