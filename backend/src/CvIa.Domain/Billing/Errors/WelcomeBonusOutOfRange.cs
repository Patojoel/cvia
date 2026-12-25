using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-081 R1.</summary>
public sealed class WelcomeBonusOutOfRange() : BusinessRuleViolation("WELCOME_BONUS_OUT_OF_RANGE", "Les crédits de bienvenue vont de 0 à 20.");