using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-025 R2 : le solde ne couvre pas le coût de l'action.</summary>
public sealed class InsufficientCredits() : BusinessRuleViolation("INSUFFICIENT_CREDITS", "Votre solde ne suffit pas. Rechargez vos crédits pour continuer.");