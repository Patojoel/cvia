using CvIa.Application.Shared;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Queries.HasPendingPayment;

/// <summary>En attente : demandé depuis moins de <see cref="Payment.PendingFor"/> et sans fin (UC-023 R11).</summary>
public sealed class HasPendingPaymentHandler(IPendingPaymentReader reader, TimeProvider clock)
    : IQueryHandler<HasPendingPaymentQuery, PendingPaymentReadModel>
{
    public async Task<PendingPaymentReadModel> Handle(HasPendingPaymentQuery query, CancellationToken cancellationToken) =>
        new(await reader.HasPendingSince(query.UserId, clock.GetUtcNow() - Payment.PendingFor, cancellationToken));
}