namespace CvIa.Domain.Billing;

/// <summary>UC-076 R2 : la liste fermée des motifs d'une correction de solde.</summary>
public enum CreditAdjustmentReason
{
    TaskRefund,
    UncreditedPayment,

    /// <summary>Ajouté, il expire comme des crédits offerts (R5).</summary>
    CommercialGesture,

    ErrorReversal,
}