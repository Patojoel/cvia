namespace CvIa.Domain.Identity;

/// <summary>Donnée de référence : aucun <c>userId</c>.</summary>
public interface ICountryRepository
{
    Task<Country?> Find(string code, CancellationToken cancellationToken);

    Task Save(Country country, CancellationToken cancellationToken);
}