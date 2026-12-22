using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>UC-007b R3 : pas de changement de pays pendant un paiement en attente.</summary>
public sealed class CountryChangeWhilePaymentPending() : BusinessRuleViolation("PAYMENT_PENDING", "Un paiement est en cours. Attendez sa fin pour changer de pays.");