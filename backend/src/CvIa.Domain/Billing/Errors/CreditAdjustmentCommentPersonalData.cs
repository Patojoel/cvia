using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-073 R3 : le commentaire part au journal, qui ne s'efface pas ; un numéro n'y entre pas.</summary>
public sealed class CreditAdjustmentCommentPersonalData()
    : BusinessRuleViolation("CREDIT_ADJUSTMENT_COMMENT_PERSONAL_DATA", "Retirez le numéro du commentaire : n'écrivez ni numéro ni nom.");