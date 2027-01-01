using CvIa.Application.JobOffers;
using CvIa.Domain.JobOffers;
using CvIa.Infrastructure.JobSearches.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobOffers.Persistence;

/// <summary>
/// Une offre s'insère (INSERT strict : un id déjà pris donne 409), puis sa fiche s'écrit avec la <c>version</c> lue (verrou optimiste).
/// </summary>
internal sealed class EfJobOfferRepository(CvIaDbContext db, TimeProvider clock) : IJobOfferRepository
{
    public Task LockAccount(Guid userId, CancellationToken cancellationToken)
    {
        var account = $"job-offer:{userId}";
        return BoundedLock.Take(
            db,
            () => db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({account}, 0))", cancellationToken),
            cancellationToken);
    }

    public async Task<JobOffer?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var offer = await db.JobOffers.SingleOrDefaultAsync(o => o.Id == id && o.UserId == userId, cancellationToken);
        if (offer is null)
        {
            return null;
        }

        var sheet = await db.JobOfferSheets.SingleOrDefaultAsync(s => s.OfferId == id && s.UserId == userId, cancellationToken);
        return JobOffer.Restore(
            offer.Id,
            offer.UserId,
            Enum.Parse<JobOfferSource>(offer.Source, ignoreCase: true),
            offer.JobId,
            offer.CreatedAt,
            sheet is null ? null : JobOfferSheetJson.Deserialize(sheet.Sheet),
            offer.Version);
    }

    public Task<int> CountSince(Guid userId, DateTimeOffset since, CancellationToken cancellationToken) =>
        db.JobOffers.CountAsync(o => o.UserId == userId && o.CreatedAt >= since, cancellationToken);

    public Task Save(JobOffer offer, CancellationToken cancellationToken)
    {
        JobOfferRecord record;
        if (offer.IsNew)
        {
            record = new JobOfferRecord
            {
                Id = offer.Id,
                UserId = offer.UserId,
                Source = offer.Source.ToString().ToLowerInvariant(),
                JobId = offer.JobId,
                CreatedAt = offer.CreatedAt,
                Version = 0,
            };
            db.JobOffers.Add(record);
        }
        else
        {
            record = db.JobOffers.Local.Single(o => o.Id == offer.Id);
            db.Entry(record).Property(o => o.Version).OriginalValue = offer.Version;
            record.Version = offer.Version + 1;
        }

        if (offer.IsSheetChanged && offer.Sheet is { } sheet)
        {
            WriteSheet(offer, sheet);
        }

        return Task.CompletedTask;
    }

    private void WriteSheet(JobOffer offer, JobOfferSheet sheet)
    {
        var existing = db.JobOfferSheets.Local.SingleOrDefault(s => s.OfferId == offer.Id);
        var record = existing ?? new JobOfferSheetRecord { OfferId = offer.Id, UserId = offer.UserId };
        record.Sheet = JobOfferSheetJson.Serialize(sheet);
        record.Language = sheet.Language;
        record.UpdatedAt = clock.GetUtcNow();
        if (existing is null)
        {
            db.JobOfferSheets.Add(record);
        }
    }
}