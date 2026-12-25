namespace CvIa.Domain.Billing;

/// <summary>Les codes des motifs : écrits en base, au journal et renvoyés au front, un contrat qui ne se renomme pas.</summary>
public static class CreditAdjustmentReasons
{
    public const string TaskRefund = "task_refund";
    public const string UncreditedPayment = "uncredited_payment";
    public const string CommercialGesture = "commercial_gesture";
    public const string ErrorReversal = "error_reversal";

    public static string Code(CreditAdjustmentReason reason) => reason switch
    {
        CreditAdjustmentReason.TaskRefund => TaskRefund,
        CreditAdjustmentReason.UncreditedPayment => UncreditedPayment,
        CreditAdjustmentReason.CommercialGesture => CommercialGesture,
        CreditAdjustmentReason.ErrorReversal => ErrorReversal,
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null),
    };

    public static CreditAdjustmentReason Parse(string code) => code switch
    {
        TaskRefund => CreditAdjustmentReason.TaskRefund,
        UncreditedPayment => CreditAdjustmentReason.UncreditedPayment,
        CommercialGesture => CreditAdjustmentReason.CommercialGesture,
        ErrorReversal => CreditAdjustmentReason.ErrorReversal,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, null),
    };
}