using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-079 : le pack a été retiré pendant que le candidat payait.</summary>
public sealed class CreditPackUnavailable() : BusinessRuleViolation("CREDIT_PACK_UNAVAILABLE", "Ce pack n'est plus proposé.");