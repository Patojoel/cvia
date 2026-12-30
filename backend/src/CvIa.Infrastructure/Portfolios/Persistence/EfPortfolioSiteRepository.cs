using CvIa.Domain.Portfolios;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Portfolios.Persistence;

/// <summary>Le site du compte, verrou optimiste ; l'unicité de l'adresse est tenue par son index.</summary>
internal sealed class EfPortfolioSiteRepository(CvIaDbContext db) : IPortfolioSiteRepository
{
    public async Task<PortfolioSite?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var record = await db.PortfolioSites.SingleOrDefaultAsync(s => s.UserId == userId, cancellationToken);
        return record is null
            ? null
            : PortfolioSite.Restore(
                record.UserId, new SitePublication(record.Address, record.ShowsPhone, record.IsListed), record.PublishedAt, record.Version);
    }

    public Task Save(PortfolioSite site, CancellationToken cancellationToken)
    {
        PortfolioSiteRecord record;
        if (site.IsNew)
        {
            record = new PortfolioSiteRecord { UserId = site.UserId };
            db.PortfolioSites.Add(record);
        }
        else
        {
            record = db.PortfolioSites.Local.Single(s => s.UserId == site.UserId);
            db.Entry(record).Property(s => s.Version).OriginalValue = site.Version;
            record.Version = site.Version + 1;
        }

        record.Address = site.Address;
        record.ShowsPhone = site.ShowsPhone;
        record.IsListed = site.IsListed;
        record.PublishedAt = site.PublishedAt;
        return Task.CompletedTask;
    }
}