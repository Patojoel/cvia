using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-076 R6 : un admin ne corrige pas son propre solde.</summary>
public sealed class CreditAdjustmentOwnAccount()
    : BusinessRuleViolation("CREDIT_ADJUSTMENT_OWN_ACCOUNT", "Vous ne pouvez pas corriger votre propre solde.");