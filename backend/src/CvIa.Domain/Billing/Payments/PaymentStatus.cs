namespace CvIa.Domain.Billing.Payments;

/// <summary>Le statut montré au candidat, déduit de la fin et de l'heure (UC-023, étapes de l'objet) : jamais stocké.</summary>
public enum PaymentStatus
{
    Pending,
    Expired,
    Confirmed,
    Failed,
}

public static class PaymentStatuses
{
    public static PaymentStatus Deduce(PaymentStepOutcome? outcome, DateTimeOffset requestedAt, DateTimeOffset now) => outcome switch
    {
        PaymentStepOutcome.Confirmed => PaymentStatus.Confirmed,
        PaymentStepOutcome.Rejected => PaymentStatus.Failed,
        _ => now < requestedAt + Payment.PendingFor ? PaymentStatus.Pending : PaymentStatus.Expired,
    };

    public static string Code(PaymentStatus status) => status switch
    {
        PaymentStatus.Pending => "pending",
        PaymentStatus.Expired => "expired",
        PaymentStatus.Confirmed => "confirmed",
        PaymentStatus.Failed => "failed",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };
}