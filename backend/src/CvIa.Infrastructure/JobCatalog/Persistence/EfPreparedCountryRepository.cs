using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Persistence;

internal sealed class EfPreparedCountryRepository(CvIaDbContext db, OutboxWriter outbox) : IPreparedCountryRepository
{
    public async Task<PreparedCountry?> Find(string countryCode, CancellationToken cancellationToken) =>
        await db.PreparedCountries.SingleOrDefaultAsync(c => c.CountryCode == countryCode, cancellationToken) is { } record
            ? PreparedCountry.Restore(record.CountryCode, record.Position, record.ReadySince)
            : null;

    public async Task<int> NextPosition(CancellationToken cancellationToken) =>
        (await db.PreparedCountries.MaxAsync(c => (short?)c.Position, cancellationToken) ?? 0) + 1;

    public async Task Save(PreparedCountry country, CancellationToken cancellationToken)
    {
        if (!country.IsNew)
        {
            var record = await db.PreparedCountries.SingleAsync(c => c.CountryCode == country.CountryCode, cancellationToken);
            record.ReadySince = country.ReadySince;
        }
        else
        {
            db.PreparedCountries.Add(new PreparedCountryRecord
            {
                CountryCode = country.CountryCode,
                Position = checked((short)country.Position),
            });
        }

        outbox.Add(country.PullEvents());
    }
}