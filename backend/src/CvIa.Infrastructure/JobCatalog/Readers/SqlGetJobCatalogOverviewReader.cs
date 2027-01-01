using CvIa.Application.JobCatalog.Night;
using CvIa.Application.JobCatalog.Queries.GetJobCatalogOverview;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Readers;

/// <summary>Des sites publics, sans propriétaire : aucun filtre <c>user_id</c>.</summary>
internal sealed class SqlGetJobCatalogOverviewReader(CvIaDbContext db) : IGetJobCatalogOverviewReader
{
    public async Task<IReadOnlyList<PreparedCountryReadModel>> Countries(DateOnly today, CancellationToken cancellationToken)
    {
        var postings = (await db.Database.SqlQuery<PostingRow>($"""
            SELECT j.country_code AS country_code,
                   count(*) FILTER (WHERE j.visible_until >= {today})::int AS open,
                   count(*) FILTER (WHERE j.visible_until >= {today} AND j.posted_on IS NULL)::int AS undated,
                   count(*) FILTER (WHERE c.added_on = (SELECT max(night) FROM source_readings))::int AS added
            FROM job_postings j
            JOIN job_posting_contents c ON c.posting_id = j.id
            GROUP BY j.country_code
            """).ToListAsync(cancellationToken)).ToDictionary(row => row.CountryCode, StringComparer.Ordinal);
        var rows = await db.Database.SqlQuery<CountryRow>($"""
            SELECT p.country_code AS country_code, p.position AS position, p.ready_since AS ready_since,
                   count(*) FILTER (WHERE st.step = 'to_check')::int AS to_check,
                   count(*) FILTER (WHERE st.step = 'active')::int AS active,
                   count(*) FILTER (WHERE st.step = 'stopped')::int AS stopped,
                   count(*) FILTER (WHERE st.step = 'broken')::int AS broken,
                   count(*) FILTER (WHERE st.step = 'discarded')::int AS discarded
            FROM prepared_countries p
            LEFT JOIN job_sources s ON s.country_code = p.country_code
            LEFT JOIN LATERAL (
                SELECT c.step
                FROM job_source_completed_steps c
                WHERE c.source_id = s.id AND c.outcome = 'confirmed'
                ORDER BY c.completed_at DESC, c.state_id DESC
                LIMIT 1) st ON TRUE
            GROUP BY p.country_code, p.position, p.ready_since
            ORDER BY p.position, p.country_code
            """).ToListAsync(cancellationToken);

        return [.. rows.Select(row =>
        {
            var found = postings.GetValueOrDefault(row.CountryCode);
            return new PreparedCountryReadModel(
                row.CountryCode,
                row.Position,
                row.ReadySince,
                new JobSourceStepCountsReadModel(row.ToCheck, row.Active, row.Stopped, row.Broken, row.Discarded),
                found?.Open ?? 0,
                found?.Added ?? 0,
                found is { Open: > 0 } ? (double)found.Undated / found.Open : null);
        })];
    }

    // Les lectures de l'IA sont comptées comme leur plafond (INightWork.AiCalls), du début à la fin du jour. Le coût prend aussi les titres.
    public async Task<LastNightReadModel?> LastNight(string timeZone, CancellationToken cancellationToken)
    {
        var nights = await db.Database.SqlQuery<NightRow>($"""
            WITH last AS (SELECT max(night) AS night FROM source_readings),
            readings AS (
                SELECT r.id, r.requested_at, e.completed_at
                FROM source_readings r
                JOIN last ON r.night = last.night
                LEFT JOIN source_reading_completed_steps e ON e.reading_id = r.id),
            counts AS (
                SELECT count(*) FILTER (WHERE c.kind = 'listed')::int AS read,
                       COALESCE(sum(c.number) FILTER (WHERE c.kind = 'added'), 0)::int AS added,
                       COALESCE(sum(c.number) FILTER (WHERE c.kind = 'updated'), 0)::int AS updated,
                       COALESCE(sum(c.number) FILTER (WHERE c.kind = 'removed'), 0)::int AS removed,
                       COALESCE(sum(c.number) FILTER (WHERE c.kind = 'duplicate'), 0)::int AS duplicates,
                       COALESCE(sum(c.number) FILTER (WHERE c.kind = 'money'), 0)::int AS money,
                       COALESCE(sum(c.number) FILTER (WHERE c.kind = 'waiting'), 0)::int AS waiting
                FROM readings r
                JOIN source_reading_counts c ON c.reading_id = r.id),
            calls AS (
                SELECT count(*) FILTER (WHERE a.action = 'posting.read')::int AS made,
                       CASE WHEN count(*) = 0 THEN 0 ELSE sum(x.cost_usd_micros)::bigint END AS cost
                FROM ai_calls a
                CROSS JOIN last
                LEFT JOIN ai_call_results x ON x.call_id = a.id
                WHERE a.called_at >= (last.night::timestamp AT TIME ZONE {timeZone})
                  AND a.called_at < ((last.night + 1)::timestamp AT TIME ZONE {timeZone})
                  AND (a.action = 'trade.classify'
                       OR (a.action = 'posting.read' AND a.job_id IN (SELECT id FROM readings))))
            SELECT last.night AS night, min(r.requested_at) AS started_at,
                   CASE WHEN count(*) = count(r.completed_at) THEN max(r.completed_at) END AS ended_at,
                   count(*)::int AS planned, counts.read, counts.added, counts.updated, counts.removed, counts.duplicates,
                   counts.money, counts.waiting, calls.made, calls.cost
            FROM readings r
            CROSS JOIN last
            CROSS JOIN counts
            CROSS JOIN calls
            GROUP BY last.night, counts.read, counts.added, counts.updated, counts.removed, counts.duplicates, counts.money,
                     counts.waiting, calls.made, calls.cost
            """).ToListAsync(cancellationToken);
        if (nights is not [var night])
        {
            return null;
        }

        var failures = await db.Database.SqlQuery<FailureRow>($"""
            SELECT s.id AS source_id, s.name AS name, s.country_code AS country_code, e.reason AS reason
            FROM source_readings r
            JOIN source_reading_completed_steps e ON e.reading_id = r.id AND e.outcome IN ('failed', 'refused')
            JOIN job_sources s ON s.id = r.source_id
            WHERE r.night = {night.Night}
            """).ToListAsync(cancellationToken);
        return new LastNightReadModel(
            night.Night, night.StartedAt, night.EndedAt, night.Read, night.Planned, night.Added, night.Updated, night.Removed,
            night.Duplicates, night.Money, night.Waiting, night.Made, MaxAiReadings: 0, night.Cost,
            [.. failures.Select(f => new NightFailureReadModel(f.SourceId, f.Name, f.CountryCode, f.Reason, 0, null))]);
    }

    public async Task<IReadOnlyList<JobCatalogTodoReadModel>> SourcesToHandle(
        DateOnly night, DateTimeOffset since, CancellationToken cancellationToken)
    {
        // Une étape écrite par la nuit n'a pas d'auteur : un geste de l'administrateur n'est pas à traiter.
        var rows = await db.Database.SqlQuery<TodoRow>($"""
            SELECT CASE WHEN st.step = 'discarded' THEN 'source_discarded' ELSE 'source_broken' END AS kind,
                   s.country_code AS country_code, s.id AS source_id, s.name AS name,
                   CASE WHEN st.step = 'active' THEN e.reason
                        WHEN st.step = 'discarded' AND e.outcome = 'refused' THEN e.reason END AS reason
            FROM job_sources s
            JOIN prepared_countries p ON p.country_code = s.country_code
            JOIN LATERAL (
                SELECT c.step, c.state_id, c.completed_at
                FROM job_source_completed_steps c
                WHERE c.source_id = s.id AND c.outcome = 'confirmed'
                ORDER BY c.completed_at DESC, c.state_id DESC
                LIMIT 1) st ON TRUE
            JOIN job_source_states q ON q.id = st.state_id
            LEFT JOIN LATERAL (
                SELECT x.outcome, x.reason
                FROM source_readings r
                JOIN source_reading_completed_steps x ON x.reading_id = r.id
                WHERE r.source_id = s.id AND r.night >= {night}
                ORDER BY r.night DESC
                LIMIT 1) e ON TRUE
            WHERE st.step = 'broken'
               OR (st.step = 'discarded' AND q.requested_by IS NULL AND st.completed_at >= {since})
               OR (st.step = 'active' AND e.reason = {NightStops.PagesRefused})
            ORDER BY p.position, s.name, s.id
            """).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new JobCatalogTodoReadModel(row.Kind, row.CountryCode, row.SourceId, row.Name, row.Reason))];
    }

    public async Task<bool> IsNightWithoutReading(DateOnly night, DateTimeOffset since, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<bool>($"""
            SELECT (NOT EXISTS (
                       SELECT 1 FROM source_readings r
                       JOIN source_reading_counts n ON n.reading_id = r.id AND n.kind = 'listed'
                       WHERE r.night >= {night})
                   AND EXISTS (
                       SELECT 1
                       FROM job_sources s
                       JOIN LATERAL (
                           SELECT c.step, c.completed_at
                           FROM job_source_completed_steps c
                           WHERE c.source_id = s.id AND c.outcome = 'confirmed'
                           ORDER BY c.completed_at DESC, c.state_id DESC
                           LIMIT 1) st ON TRUE
                       WHERE st.step = 'active' AND st.completed_at < {since})) AS "Value"
            """).SingleAsync(cancellationToken);

    private sealed record TodoRow(string Kind, string CountryCode, Guid SourceId, string Name, string? Reason);

    private sealed record PostingRow(string CountryCode, int Open, int Undated, int Added);

    private sealed record NightRow(
        DateOnly Night, DateTimeOffset StartedAt, DateTimeOffset? EndedAt, int Planned, int Read, int Added, int Updated,
        int Removed, int Duplicates, int Money, int Waiting, int Made, long? Cost);

    private sealed record FailureRow(Guid SourceId, string Name, string CountryCode, string? Reason);

    private sealed record CountryRow(
        string CountryCode, short Position, DateTimeOffset? ReadySince, int ToCheck, int Active, int Stopped, int Broken, int Discarded);
}