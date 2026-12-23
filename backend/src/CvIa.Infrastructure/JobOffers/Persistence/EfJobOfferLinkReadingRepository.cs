using CvIa.Application.JobOffers;
using CvIa.Domain.JobOffers;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobOffers.Persistence;

/// <summary>Une lecture par adresse (index unique sur le hachage) ; une lecture périmée est remplacée par la nouvelle.</summary>
internal sealed class EfJobOfferLinkReadingRepository(CvIaDbContext db) : IJobOfferLinkReadingRepository
{
    public async Task<JobOfferLinkReading?> Find(string urlHash, CancellationToken cancellationToken)
    {
        var record = await db.JobOfferLinkReadings.SingleOrDefaultAsync(r => r.UrlHash == urlHash, cancellationToken);
        return record is null
            ? null
            : new JobOfferLinkReading(record.Id, record.UrlHash, record.Url, JobOfferSheetJson.Deserialize(record.Sheet), record.ReadAt);
    }

    public async Task Put(JobOfferLinkReading reading, CancellationToken cancellationToken)
    {
        var record = db.JobOfferLinkReadings.Local.SingleOrDefault(r => r.UrlHash == reading.UrlHash)
            ?? await db.JobOfferLinkReadings.SingleOrDefaultAsync(r => r.UrlHash == reading.UrlHash, cancellationToken);
        if (record is null)
        {
            record = new JobOfferLinkReadingRecord { Id = reading.Id, UrlHash = reading.UrlHash };
            db.JobOfferLinkReadings.Add(record);
        }

        record.Url = reading.Url;
        record.Sheet = JobOfferSheetJson.Serialize(reading.Sheet);
        record.Language = reading.Sheet.Language;
        record.ReadAt = reading.ReadAt;
    }
}