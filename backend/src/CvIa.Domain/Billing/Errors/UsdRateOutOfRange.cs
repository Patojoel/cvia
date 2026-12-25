using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>Q13.</summary>
public sealed class UsdRateOutOfRange() : BusinessRuleViolation("USD_RATE_OUT_OF_RANGE", "Le taux doit être compris entre 1 et 1 000 000 000.");