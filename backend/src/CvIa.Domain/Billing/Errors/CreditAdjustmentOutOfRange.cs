using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-076 R4 : de 1 à 100 crédits, ajoutés ou retirés.</summary>
public sealed class CreditAdjustmentOutOfRange()
    : BusinessRuleViolation("CREDIT_ADJUSTMENT_OUT_OF_RANGE", "Une correction porte sur 1 à 100 crédits.");