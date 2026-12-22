namespace CvIa.Application.Billing.Queries.HasPendingPayment;

public interface IPendingPaymentReader
{
    Task<bool> HasPendingSince(Guid userId, DateTimeOffset since, CancellationToken cancellationToken);
}