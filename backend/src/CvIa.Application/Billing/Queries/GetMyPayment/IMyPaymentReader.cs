using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Queries.GetMyPayment;

/// <summary>Une ligne lue : le paiement de ce compte et sa fin, s'il en a une.</summary>
public sealed record MyPaymentRow(Guid Id, string Method, int Credits, long AmountMinor, string Currency, DateTimeOffset RequestedAt, PaymentStepOutcome? Outcome);

public interface IMyPaymentReader
{
    /// <summary>Le paiement, seulement s'il appartient à ce compte ; sinon <c>null</c>.</summary>
    Task<MyPaymentRow?> Find(Guid userId, Guid paymentId, CancellationToken cancellationToken);
}