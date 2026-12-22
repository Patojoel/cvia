using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Queries.HasPendingPayment;

/// <summary>UC-007b R3 : le compte a-t-il un paiement en attente (moins de 10 minutes, sans réponse) ? Lue par Identity.</summary>
public sealed record HasPendingPaymentQuery(Guid UserId) : IQuery<PendingPaymentReadModel>;