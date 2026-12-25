using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-079 R3 : retirer le dernier pack en vente demande une confirmation.</summary>
public sealed class LastCreditPackOnSale() : BusinessRuleViolation("LAST_CREDIT_PACK_ON_SALE", "La recharge sera fermée dans ce pays. Confirmez pour continuer.");