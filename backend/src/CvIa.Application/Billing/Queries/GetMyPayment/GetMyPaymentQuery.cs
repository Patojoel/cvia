using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Queries.GetMyPayment;

public sealed record GetMyPaymentQuery(Guid UserId, Guid PaymentId) : IQuery<PaymentReadModel>;