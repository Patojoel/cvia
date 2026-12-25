using CvIa.Domain.Identity;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Identity.Persistence;

internal sealed class EfCountryRepository(CvIaDbContext db, OutboxWriter outbox) : ICountryRepository
{
    public async Task<Country?> Find(string code, CancellationToken cancellationToken)
    {
        var record = await db.Countries.SingleOrDefaultAsync(c => c.Code == code, cancellationToken);
        return record is null
            ? null
            : Country.Restore(new CountrySnapshot(
                record.Code,
                record.DialCode,
                record.NationalNumberLength,
                [.. record.OtpChannels.Select(IdentityCodes.ParseChannel)],
                IdentityCodes.ParseLanguage(record.DefaultLanguage),
                record.IsActive,
                record.Version));
    }

    public Task Save(Country country, CancellationToken cancellationToken)
    {
        var events = country.PullEvents();
        if (events.Count == 0)
        {
            return Task.CompletedTask;
        }

        var record = db.Countries.Local.Single(c => c.Code == country.Code);
        record.DefaultLanguage = country.DefaultLanguage.Code();
        db.Entry(record).Property(c => c.Version).OriginalValue = country.Version;
        record.Version = country.Version + 1;
        outbox.Add(events);
        return Task.CompletedTask;
    }
}