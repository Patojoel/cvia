using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-078 R4 : le prix ou les crédits du pack ont changé depuis l'affichage ; rien n'est débité sans que le candidat les ait revus.</summary>
public sealed class CreditPackChanged() : ConflictError("CREDIT_PACK_CHANGED", "Ce pack vient de changer. Vérifiez son prix, puis recommencez.");