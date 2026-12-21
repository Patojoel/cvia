using CvIa.Application.Shared;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Queries.GetMyPayment;

/// <summary>UC-023 : le statut se déduit de la fin et de l'heure (R11). Absent ou d'un autre compte : 404.</summary>
public sealed class GetMyPaymentHandler(IMyPaymentReader reader, TimeProvider clock) : IQueryHandler<GetMyPaymentQuery, PaymentReadModel>
{
    public async Task<PaymentReadModel> Handle(GetMyPaymentQuery query, CancellationToken cancellationToken)
    {
        var row = await reader.Find(query.UserId, query.PaymentId, cancellationToken) ?? throw new PaymentNotFound();
        var status = PaymentStatuses.Deduce(row.Outcome, row.RequestedAt, clock.GetUtcNow());
        return new PaymentReadModel(
            row.Id, PaymentStatuses.Code(status), row.Method, row.Credits, row.AmountMinor, row.Currency, row.RequestedAt,
            row.RequestedAt + Payment.PendingFor);
    }
}