using CvIa.Application.JobCatalog.Ports;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Readers;

/// <summary>Des sites publics, sans propriétaire : aucun filtre <c>user_id</c>.</summary>
internal sealed class SqlSourceFiguresReader(CvIaDbContext db) : ISourceFiguresReader
{
    public async Task<IReadOnlyDictionary<Guid, SourceFigures>> Read(
        IReadOnlyList<Guid> sourceIds, DateOnly today, CancellationToken cancellationToken)
    {
        Guid[] ids = [.. sourceIds];
        var rows = await db.Database.SqlQuery<Row>($"""
            WITH ok AS (
                SELECT r.source_id, max(r.night) AS night
                FROM source_readings r
                JOIN source_reading_counts n ON n.reading_id = r.id AND n.kind = 'listed'
                WHERE r.source_id = ANY({ids})
                GROUP BY r.source_id),
            failed AS (
                SELECT r.source_id, count(*)::int AS nights, (array_agg(e.reason ORDER BY r.night DESC))[1] AS reason
                FROM source_readings r
                JOIN source_reading_completed_steps e ON e.reading_id = r.id AND e.outcome = 'failed'
                LEFT JOIN ok ON ok.source_id = r.source_id
                WHERE r.source_id = ANY({ids}) AND (ok.night IS NULL OR r.night > ok.night)
                  AND r.requested_at >= COALESCE(
                      (SELECT max(c.completed_at) FROM job_source_completed_steps c
                       WHERE c.source_id = r.source_id AND c.step = 'active' AND c.outcome = 'confirmed'), r.requested_at)
                GROUP BY r.source_id),
            carried AS (
                SELECT p.source_id, count(DISTINCT j.id)::int AS postings
                FROM source_pages p
                JOIN LATERAL (
                    SELECT x.posting_id
                    FROM source_page_readings x
                    WHERE x.page_id = p.id
                    ORDER BY x.night DESC
                    LIMIT 1) l ON TRUE
                JOIN job_postings j ON j.id = l.posting_id AND j.visible_until >= {today}
                WHERE p.source_id = ANY({ids})
                GROUP BY p.source_id)
            SELECT s.id AS id, COALESCE(c.postings, 0) AS open_postings, ok.night AS last_read_on,
                   COALESCE(f.nights, 0) AS failed_nights, f.reason AS failure_reason
            FROM unnest({ids}) AS s(id)
            LEFT JOIN ok ON ok.source_id = s.id
            LEFT JOIN failed f ON f.source_id = s.id
            LEFT JOIN carried c ON c.source_id = s.id
            """).ToListAsync(cancellationToken);
        return rows.ToDictionary(
            row => row.Id, row => new SourceFigures(row.OpenPostings, row.LastReadOn, row.FailedNights, row.FailureReason));
    }

    private sealed record Row(Guid Id, int OpenPostings, DateOnly? LastReadOn, int FailedNights, string? FailureReason);
}