using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Queries.GetMyPaymentMethods;

public sealed record GetMyPaymentMethodsQuery(Guid UserId) : IQuery<PaymentMethodsReadModel>;