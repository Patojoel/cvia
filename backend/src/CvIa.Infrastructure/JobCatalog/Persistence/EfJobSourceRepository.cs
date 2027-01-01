using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Persistence;

/// <summary>Des sites publics, sans propriétaire : aucun filtre <c>user_id</c>.</summary>
internal sealed class EfJobSourceRepository(CvIaDbContext db, OutboxWriter outbox) : IJobSourceRepository
{
    private const string Confirmed = "confirmed";

    public async Task<IReadOnlySet<string>> SiteKeys(string countryCode, CancellationToken cancellationToken) =>
        (await db.JobSources.Where(s => s.CountryCode == countryCode).Select(s => s.SiteKey).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.Ordinal);

    public async Task<JobSource> Get(Guid id, CancellationToken cancellationToken)
    {
        var source = await db.JobSources.SingleOrDefaultAsync(s => s.Id == id, cancellationToken) ?? throw new JobSourceNotFound();
        var access = await db.JobSourceAccesses.SingleAsync(a => a.SourceId == id, cancellationToken);
        var done = await db.JobSourceCompletedSteps
            .Where(s => s.SourceId == id && s.Outcome == Confirmed)
            .OrderByDescending(s => s.CompletedAt)
            .ThenByDescending(s => s.StateId)
            .FirstAsync(cancellationToken);
        var step = await db.JobSourceStates.SingleAsync(s => s.Id == done.StateId, cancellationToken);
        var robots = await db.JobSourceRobots.SingleOrDefaultAsync(r => r.SourceId == id, cancellationToken);
        var terms = await db.JobSourceTerms.SingleOrDefaultAsync(t => t.SourceId == id, cancellationToken);
        var isSiteBlocked = await JobSourceTrialQueries.IsSiteBlocked(db, id, access.Revision, cancellationToken)
            || await JobSourceTrialQueries.IsBlockedAtNight(db, id, cancellationToken);

        return JobSource.Restore(source.Id, source.Version, new JobSourceSnapshot(
            source.CountryCode,
            source.Name,
            source.Category,
            new SiteAddress(source.SiteUrl, source.SiteKey),
            new SourceAccess(access.ListUrl, access.Mode, access.Platform, access.LinkFilter, access.RequestBody, access.Revision),
            step.Id,
            step.Step,
            step.Reason,
            step.RequestedBy,
            step.RequestedAt,
            robots is null ? null : new SourceRobots(robots.CheckedUrl, robots.Verdict, robots.DelaySeconds, robots.CheckedAt),
            terms is null
                ? null
                : new SourceTerms(terms.Verdict, terms.Note, terms.ReviewerName, DateOnly.FromDateTime(terms.ReviewedAt.UtcDateTime)),
            isSiteBlocked));
    }

    public async Task<Guid?> FindId(string countryCode, string siteKey, CancellationToken cancellationToken) =>
        await db.JobSources
            .Where(s => s.CountryCode == countryCode && s.SiteKey == siteKey)
            .Select(s => (Guid?)s.Id)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task Save(JobSource source, CancellationToken cancellationToken)
    {
        var record = await db.JobSources.SingleAsync(s => s.Id == source.Id, cancellationToken);
        record.Version = source.Version + 1;
        db.Entry(record).Property(s => s.Version).OriginalValue = source.Version;

        var access = await db.JobSourceAccesses.SingleAsync(a => a.SourceId == source.Id, cancellationToken);
        access.ListUrl = source.Access.ListUrl;
        access.Mode = source.Access.Mode;
        access.Platform = source.Access.Platform;
        access.LinkFilter = source.Access.LinkFilter;
        access.RequestBody = source.Access.RequestBody;
        access.Revision = source.Access.Revision;

        await SaveRobots(source, cancellationToken);
        await SaveTerms(source, cancellationToken);

        if (!await db.JobSourceStates.AnyAsync(s => s.Id == source.StepId, cancellationToken))
        {
            AddStep(source);
        }

        outbox.Add(source.PullEvents());
    }

    private async Task SaveRobots(JobSource source, CancellationToken cancellationToken)
    {
        var record = await db.JobSourceRobots.SingleOrDefaultAsync(r => r.SourceId == source.Id, cancellationToken);
        if (source.Robots is not { } robots)
        {
            if (record is not null)
            {
                db.JobSourceRobots.Remove(record);
            }

            return;
        }

        record ??= db.JobSourceRobots.Add(new JobSourceRobotsRecord { SourceId = source.Id }).Entity;
        record.CheckedUrl = robots.CheckedUrl;
        record.Verdict = robots.Verdict;
        record.DelaySeconds = robots.DelaySeconds;
        record.CheckedAt = robots.CheckedAt;
    }

    private async Task SaveTerms(JobSource source, CancellationToken cancellationToken)
    {
        var record = await db.JobSourceTerms.SingleOrDefaultAsync(t => t.SourceId == source.Id, cancellationToken);
        if (source.Terms is not { } terms)
        {
            if (record is not null)
            {
                db.JobSourceTerms.Remove(record);
            }

            return;
        }

        record ??= db.JobSourceTerms.Add(new JobSourceTermsRecord { SourceId = source.Id }).Entity;
        record.Verdict = terms.Verdict;
        record.Note = terms.Note;
        record.ReviewerName = terms.ReviewerName;
        record.ReviewedAt = new DateTimeOffset(terms.ReviewedOn, TimeOnly.MinValue, TimeSpan.Zero);
    }

    // Une action immédiate : l'intention et l'étape terminée dans la même transaction.
    private void AddStep(JobSource source)
    {
        db.JobSourceStates.Add(new JobSourceStateRecord
        {
            Id = source.StepId,
            SourceId = source.Id,
            Step = source.Step,
            Reason = source.StepReason,
            RequestedBy = source.StepRequestedBy,
            RequestedAt = source.StepAt,
        });
        db.JobSourceCompletedSteps.Add(new JobSourceCompletedStepRecord
        {
            StateId = source.StepId,
            SourceId = source.Id,
            Step = source.Step,
            Outcome = Confirmed,
            CompletedAt = source.StepAt,
        });
    }

    // Une source importée : sa première étape est demandée et terminée dans la même transaction.
    public Task Add(IReadOnlyList<JobSource> sources, CancellationToken cancellationToken)
    {
        foreach (var source in sources)
        {
            db.JobSources.Add(new JobSourceRecord
            {
                Id = source.Id,
                CountryCode = source.CountryCode,
                Name = source.Name,
                Category = source.Category,
                SiteUrl = source.Site.Url,
                SiteKey = source.Site.Key,
                Version = 1,
            });
            db.JobSourceAccesses.Add(new JobSourceAccessRecord
            {
                SourceId = source.Id,
                ListUrl = source.Access.ListUrl,
                Mode = source.Access.Mode,
                Platform = source.Access.Platform,
                LinkFilter = source.Access.LinkFilter,
                RequestBody = source.Access.RequestBody,
                Revision = source.Access.Revision,
            });
            AddStep(source);
        }

        return Task.CompletedTask;
    }
}