using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>
/// UC-076 R9 : un remboursement de tâche ou un paiement non crédité désigne sa tâche ou son paiement, du même compte, pas déjà rendu ni
/// crédité, et n'ajoute pas plus de crédits que lui. Les autres motifs ne désignent rien.
/// </summary>
public sealed class CreditAdjustmentSourceInvalid()
    : BusinessRuleViolation("CREDIT_ADJUSTMENT_SOURCE_INVALID", "Ce paiement ou cette tâche ne se corrige pas ainsi.");