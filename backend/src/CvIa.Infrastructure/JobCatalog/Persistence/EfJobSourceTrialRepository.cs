using System.Text.Json;

using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Persistence;

internal sealed class EfJobSourceTrialRepository(CvIaDbContext db) : IJobSourceTrialRepository
{
    public static readonly JsonSerializerOptions Preview = new(JsonSerializerDefaults.Web);

    public Task LockSource(Guid sourceId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlAsync($"SELECT id FROM job_sources WHERE id = {sourceId} FOR UPDATE", cancellationToken);

    public Task<bool> IsRunning(Guid sourceId, CancellationToken cancellationToken) =>
        db.JobSourceTrials.AnyAsync(
            t => t.SourceId == sourceId && !db.AiJobCompletedSteps.Any(step => step.JobId == t.JobId), cancellationToken);

    public async Task<JobSourceTrial?> FindByJob(Guid jobId, CancellationToken cancellationToken)
    {
        var record = await db.JobSourceTrials.AsNoTracking().SingleOrDefaultAsync(t => t.JobId == jobId, cancellationToken);
        return record is null
            ? null
            : new JobSourceTrial(
                record.JobId, record.SourceId, record.Revision, record.RequestedAt,
                record.Preview is null ? null : JsonSerializer.Deserialize<TrialReport>(record.Preview, Preview));
    }

    public async Task<(int Count, DateTimeOffset? Oldest)> LockRequestedSince(DateTimeOffset since, CancellationToken cancellationToken)
    {
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtext('source.trial'))", cancellationToken);
        var asked = db.JobSourceTrials.Where(t => t.RequestedAt > since);
        return (await asked.CountAsync(cancellationToken), await asked.MinAsync(t => (DateTimeOffset?)t.RequestedAt, cancellationToken));
    }

    public async Task<bool> HasSucceeded(Guid sourceId, int revision, CancellationToken cancellationToken) =>
        await db.JobSourceTrials
            .Where(t => t.SourceId == sourceId && t.Revision == revision && t.ReadCount != null)
            .OrderByDescending(t => t.RequestedAt)
            .ThenByDescending(t => t.JobId)
            .Select(t => t.ReadCount)
            .FirstOrDefaultAsync(cancellationToken) > 0;

    // Toujours relu en base : pendant l'essai, un autre écran a pu changer la source.
    public async Task<bool> IsStillWanted(Guid sourceId, int revision, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<bool>($"""
            SELECT EXISTS (
                SELECT 1 FROM job_source_accesses a
                WHERE a.source_id = {sourceId} AND a.revision = {revision}
                  AND (SELECT c.step FROM job_source_completed_steps c
                       WHERE c.source_id = a.source_id AND c.outcome = 'confirmed'
                       ORDER BY c.completed_at DESC, c.state_id DESC
                       LIMIT 1) <> {SourceSteps.Discarded}
                  AND NOT EXISTS (SELECT 1 FROM job_source_terms t
                                  WHERE t.source_id = a.source_id AND t.verdict IN ({TermsVerdicts.Forbidden}, {TermsVerdicts.LinkRequired}))
                  AND NOT EXISTS (SELECT 1 FROM job_source_robots r
                                  WHERE r.source_id = a.source_id AND r.checked_url = a.list_url AND r.verdict = {RobotsVerdicts.Forbidden}))
                AS "Value"
            """).ToListAsync(cancellationToken))[0];

    public Task Add(JobSourceTrial trial, CancellationToken cancellationToken)
    {
        db.JobSourceTrials.Add(new JobSourceTrialRecord
        {
            JobId = trial.JobId,
            SourceId = trial.SourceId,
            Revision = trial.Revision,
            RequestedAt = trial.RequestedAt,
            // Les données de démonstration arrivent déjà essayées.
            Preview = trial.Report is null ? null : JsonSerializer.Serialize(trial.Report, Preview),
            ReadCount = (short?)trial.Report?.ReadCount,
        });
        return Task.CompletedTask;
    }

    public async Task SaveReport(Guid jobId, TrialReport report, CancellationToken cancellationToken)
    {
        var record = await db.JobSourceTrials.SingleAsync(t => t.JobId == jobId, cancellationToken);
        record.Preview = JsonSerializer.Serialize(report, Preview);
        record.ReadCount = (short)report.ReadCount;
    }
}