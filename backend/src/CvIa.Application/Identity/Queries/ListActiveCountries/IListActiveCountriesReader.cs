namespace CvIa.Application.Identity.Queries.ListActiveCountries;

public interface IListActiveCountriesReader
{
    Task<IReadOnlyList<CountryReadModel>> ListActive(CancellationToken cancellationToken);
}