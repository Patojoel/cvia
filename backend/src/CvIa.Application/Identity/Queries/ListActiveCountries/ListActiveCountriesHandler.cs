using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Queries.ListActiveCountries;

public sealed class ListActiveCountriesHandler(IListActiveCountriesReader countries)
    : IQueryHandler<ListActiveCountriesQuery, IReadOnlyList<CountryReadModel>>
{
    public Task<IReadOnlyList<CountryReadModel>> Handle(ListActiveCountriesQuery query, CancellationToken cancellationToken) =>
        countries.ListActive(cancellationToken);
}