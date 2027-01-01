using System.Text.Json;

using CvIa.Application.JobCatalog.Queries.GetJobSource;
using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.JobCatalog.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Readers;

/// <summary>Un site public, sans propriétaire : aucun filtre <c>user_id</c>.</summary>
internal sealed class SqlGetJobSourceReader(CvIaDbContext db) : IGetJobSourceReader
{
    public async Task<JobSourceRow?> Read(Guid sourceId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT s.id AS id, s.version AS version, s.country_code AS country_code, s.name AS name, s.category AS category, s.site_url AS site_url,
                   a.list_url AS list_url, a.mode AS mode, a.platform AS platform, a.link_filter AS link_filter,
                   a.request_body AS request_body, a.revision AS revision,
                   st.step AS step, st.completed_at AS step_since, st.reason AS reason,
                   r.verdict AS robots_verdict, r.delay_seconds AS delay_seconds, r.checked_at AS checked_at,
                   t.verdict AS terms_verdict, t.note AS note, t.reviewer_name AS reviewer_name, t.reviewed_at AS reviewed_at,
                   COALESCE((SELECT y.read_count > 0 FROM job_source_trials y
                             WHERE y.source_id = s.id AND y.revision = a.revision AND y.read_count IS NOT NULL
                             ORDER BY y.requested_at DESC, y.job_id DESC
                             LIMIT 1), FALSE) AS has_successful_trial
            FROM job_sources s
            JOIN job_source_accesses a ON a.source_id = s.id
            JOIN LATERAL (
                SELECT c.step, c.completed_at, q.reason
                FROM job_source_completed_steps c
                JOIN job_source_states q ON q.id = c.state_id
                WHERE c.source_id = s.id AND c.outcome = 'confirmed'
                ORDER BY c.completed_at DESC, c.state_id DESC
                LIMIT 1) st ON TRUE
            LEFT JOIN job_source_robots r ON r.source_id = s.id AND r.checked_url = a.list_url
            LEFT JOIN job_source_terms t ON t.source_id = s.id
            WHERE s.id = {sourceId}
            """).ToListAsync(cancellationToken);

        if (rows is not [var row])
        {
            return null;
        }

        var source = new JobSourceDetailReadModel(
            row.Id, row.Version, row.CountryCode, row.Name, row.Category, row.SiteUrl, row.ListUrl, row.Mode, row.Platform, row.LinkFilter,
            row.RequestBody, row.Revision, row.Step, row.StepSince, row.Reason,
            row is { RobotsVerdict: { } verdict, CheckedAt: { } checkedAt }
                ? new JobSourceRobotsReadModel(verdict, row.DelaySeconds, checkedAt)
                : null,
            row is { TermsVerdict: { } terms, ReviewedAt: { } reviewedAt }
                ? new JobSourceTermsReadModel(terms, row.Note!, row.ReviewerName!, DateOnly.FromDateTime(reviewedAt.UtcDateTime))
                : null,
            [], [], await LastTrial(sourceId, cancellationToken));
        return new JobSourceRow(
            source, row.HasSuccessfulTrial,
            await JobSourceTrialQueries.IsSiteBlocked(db, sourceId, row.Revision, cancellationToken)
                || await JobSourceTrialQueries.IsBlockedAtNight(db, sourceId, cancellationToken));
    }

    private async Task<JobSourceTrialReadModel?> LastTrial(Guid sourceId, CancellationToken cancellationToken)
    {
        // Le coût d'un essai : la somme de ses appels, inconnue dès qu'un appel n'a pas de tarif.
        var rows = await db.Database.SqlQuery<TrialRow>($"""
            SELECT t.job_id AS job_id, t.revision AS revision, t.requested_at AS requested_at, t.preview::text AS preview,
                   t.read_count AS read_count, e.outcome AS outcome, e.error_code AS error_code,
                   (SELECT CASE WHEN count(*) FILTER (WHERE r.cost_usd_micros IS NULL) > 0 THEN NULL
                                ELSE COALESCE(sum(r.cost_usd_micros), 0)::bigint END
                    FROM ai_calls c
                    LEFT JOIN ai_call_results r ON r.call_id = c.id
                    WHERE c.job_id = t.job_id) AS cost_usd_micros
            FROM job_source_trials t
            LEFT JOIN ai_job_completed_steps e ON e.job_id = t.job_id
            WHERE t.source_id = {sourceId}
            ORDER BY t.requested_at DESC, t.job_id DESC
            LIMIT 1
            """).ToListAsync(cancellationToken);
        if (rows is not [var row])
        {
            return null;
        }

        var report = row.Preview is null ? null : JsonSerializer.Deserialize<TrialReport>(row.Preview, EfJobSourceTrialRepository.Preview);
        return new JobSourceTrialReadModel(
            row.JobId, row.Revision, row.RequestedAt,
            row.Outcome is null ? "running" : row.Outcome == AiJobCompletedStepRecordConfiguration.Succeeded ? "done" : "failed",
            row.ErrorCode, row.ReadCount, row.CostUsdMicros, report?.LinksFound ?? 0, report?.Failure, report?.SuggestedLinkFilter,
            report?.Postings ?? [], report?.Refused ?? []);
    }

    private sealed record TrialRow(
        Guid JobId, int Revision, DateTimeOffset RequestedAt, string? Preview, short? ReadCount, string? Outcome, string? ErrorCode,
        long? CostUsdMicros);

    private sealed record Row(
        Guid Id, int Version, string CountryCode, string Name, string Category, string SiteUrl, string? ListUrl, string? Mode, string? Platform,
        string? LinkFilter, string? RequestBody, int Revision, string Step, DateTimeOffset StepSince, string? Reason,
        string? RobotsVerdict, int? DelaySeconds, DateTimeOffset? CheckedAt,
        string? TermsVerdict, string? Note, string? ReviewerName, DateTimeOffset? ReviewedAt, bool HasSuccessfulTrial);
}