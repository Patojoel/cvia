using CvIa.Domain.Billing;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Persistence;

internal sealed class EfWelcomeBonusSettings(CvIaDbContext db) : IWelcomeBonusSettings
{
    public async Task<int> CreditsFor(string countryCode, CancellationToken cancellationToken) =>
        await db.BillingCountries.AsNoTracking()
            .Where(c => c.CountryCode == countryCode)
            .Select(c => (int?)c.WelcomeBonusCredits)
            .SingleOrDefaultAsync(cancellationToken) ?? 0;
}