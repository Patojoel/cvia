using CvIa.Domain.Identity;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Identity.Persistence;

internal sealed class EfCountryRepository(CvIaDbContext db) : ICountryRepository
{
    public async Task<Country?> Find(string code, CancellationToken cancellationToken)
    {
        var record = await db.Countries.AsNoTracking().SingleOrDefaultAsync(c => c.Code == code, cancellationToken);
        return record is null
            ? null
            : Country.Restore(new CountrySnapshot(
                record.Code,
                record.DialCode,
                record.NationalNumberLength,
                [.. record.OtpChannels.Select(IdentityCodes.ParseChannel)],
                IdentityCodes.ParseLanguage(record.DefaultLanguage),
                record.IsActive));
    }
}