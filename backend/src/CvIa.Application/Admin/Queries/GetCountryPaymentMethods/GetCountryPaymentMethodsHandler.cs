using CvIa.Application.Shared;
using CvIa.Domain.Billing.Errors;

namespace CvIa.Application.Admin.Queries.GetCountryPaymentMethods;

public sealed class GetCountryPaymentMethodsHandler(ICountryPaymentMethodsReader reader)
    : IQueryHandler<GetCountryPaymentMethodsQuery, CountryPaymentMethodsReadModel>
{
    public async Task<CountryPaymentMethodsReadModel> Handle(GetCountryPaymentMethodsQuery query, CancellationToken cancellationToken) =>
        await reader.Find(query.CountryCode, cancellationToken) ?? throw new BillingCountryNotFound();
}