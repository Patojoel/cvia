namespace CvIa.Domain.JobCatalog;

public interface IPreparedCountryRepository
{
    Task<PreparedCountry?> Find(string countryCode, CancellationToken cancellationToken);

    /// <summary>La place d'un pays ajouté après les autres.</summary>
    Task<int> NextPosition(CancellationToken cancellationToken);

    Task Save(PreparedCountry country, CancellationToken cancellationToken);
}