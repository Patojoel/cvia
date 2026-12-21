using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Queries.ListActiveCountries;

public sealed record ListActiveCountriesQuery : IQuery<IReadOnlyList<CountryReadModel>>;