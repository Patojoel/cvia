using CvIa.Application.Shared;
using CvIa.Domain.Billing.Errors;

namespace CvIa.Application.Admin.Queries.GetCountryCreditPacks;

public sealed class GetCountryCreditPacksHandler(ICountryCreditPacksReader reader)
    : IQueryHandler<GetCountryCreditPacksQuery, CountryCreditPacksReadModel>
{
    public async Task<CountryCreditPacksReadModel> Handle(GetCountryCreditPacksQuery query, CancellationToken cancellationToken) =>
        await reader.Find(query.CountryCode, cancellationToken) ?? throw new BillingCountryNotFound();
}