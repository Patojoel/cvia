using CvIa.Application.Identity.Queries.ListActiveCountries;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Identity.Readers;

/// <summary>Une seule table, donnée de référence publique : pas de filtre par utilisateur.</summary>
internal sealed class EfListActiveCountriesReader(CvIaDbContext db) : IListActiveCountriesReader
{
    public async Task<IReadOnlyList<CountryReadModel>> ListActive(CancellationToken cancellationToken) =>
        await db.Countries
            .AsNoTracking()
            .Where(country => country.IsActive)
            .OrderBy(country => country.Code)
            .Select(country => new CountryReadModel(
                country.Code,
                "+" + country.DialCode,
                country.NationalNumberLength,
                country.OtpChannels,
                country.DefaultLanguage))
            .ToListAsync(cancellationToken);
}