using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-076 R10 : un admin n'ajoute pas plus de 500 crédits par 24 heures, tous comptes réunis.</summary>
public sealed class CreditAdjustmentDailyLimit()
    : BusinessRuleViolation("CREDIT_ADJUSTMENT_DAILY_LIMIT", "Vous avez déjà ajouté beaucoup de crédits aujourd'hui. Réessayez demain.");