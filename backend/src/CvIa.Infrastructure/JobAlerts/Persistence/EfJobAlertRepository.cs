using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.JobSearches.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobAlerts.Persistence;

/// <summary>Une nouvelle alerte s'insère (INSERT strict : un id déjà pris donne 409) ; la dernière écriture des critères gagne.</summary>
internal sealed class EfJobAlertRepository(CvIaDbContext db) : IJobAlertRepository
{
    public async Task<JobAlert?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken) =>
        await db.JobAlerts.SingleOrDefaultAsync(a => a.Id == id && a.UserId == userId, cancellationToken) is { } record ? ToAlert(record) : null;

    public async Task<IReadOnlyList<JobAlert>> ListOfOwner(Guid userId, CancellationToken cancellationToken) =>
        (await db.JobAlerts.AsNoTracking().Where(a => a.UserId == userId).OrderBy(a => a.CreatedAt).ToListAsync(cancellationToken))
        .Select(ToAlert).ToList();

    public Task Save(JobAlert alert, CancellationToken cancellationToken)
    {
        var record = alert.IsNew ? new JobAlertRecord { Id = alert.Id, UserId = alert.UserId, CreatedAt = alert.CreatedAt } : Loaded(alert);
        record.Job = alert.Criteria.Job;
        record.Town = alert.Criteria.Town;
        record.ContractType = alert.Criteria.ContractType;
        record.MinLevel = alert.Criteria.MinLevel;
        if (alert.IsNew)
        {
            db.JobAlerts.Add(record);
        }

        return Task.CompletedTask;
    }

    public Task Delete(JobAlert alert, CancellationToken cancellationToken)
    {
        db.JobAlerts.Remove(Loaded(alert));
        return Task.CompletedTask;
    }

    private JobAlertRecord Loaded(JobAlert alert) => db.JobAlerts.Local.Single(a => a.Id == alert.Id && a.UserId == alert.UserId);

    private static JobAlert ToAlert(JobAlertRecord record) => JobAlert.Restore(
        record.Id, record.UserId, new JobAlertCriteria(record.Job, record.Town, record.ContractType, record.MinLevel), record.CreatedAt);
}

internal sealed class EfJobAlertOfferRepository(CvIaDbContext db) : IJobAlertOfferRepository
{
    public async Task<IReadOnlySet<string>> KnownUrls(Guid userId, CancellationToken cancellationToken) =>
        await db.JobAlertOffers.AsNoTracking().Where(o => o.UserId == userId).Select(o => o.UrlHash).ToHashSetAsync(cancellationToken);

    public async Task<JobAlertOffer?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken) =>
        await db.JobAlertOffers.AsNoTracking().SingleOrDefaultAsync(o => o.Id == id && o.UserId == userId, cancellationToken) is { } record
            ? new JobAlertOffer(
                record.Id, record.UserId, record.AlertId, JobSearchJson.Deserialize<JobPosting>(record.Posting), record.Level, record.FoundAt)
            : null;

    public Task Add(IReadOnlyList<JobAlertOffer> offers, CancellationToken cancellationToken)
    {
        db.JobAlertOffers.AddRange(offers.Select(offer => new JobAlertOfferRecord
        {
            Id = offer.Id,
            UserId = offer.UserId,
            AlertId = offer.AlertId,
            Posting = JobSearchJson.Serialize(offer.Posting),
            UrlHash = JobAlertRules.UrlHash(offer.Posting),
            Level = offer.Level,
            FoundAt = offer.FoundAt,
        }));
        return Task.CompletedTask;
    }
}