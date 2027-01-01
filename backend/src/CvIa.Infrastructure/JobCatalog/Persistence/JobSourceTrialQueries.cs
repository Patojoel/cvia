using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Persistence;

/// <summary>Ce que les essais d'une révision disent de la source, pour son dépôt et pour sa lecture.</summary>
internal static class JobSourceTrialQueries
{
    private const string BlockedPage = """[{"reason":"blocked"}]""";

    /// <summary>
    /// UC-120 R2 : la nuit, le site a refusé, et rien ne l'a levé depuis : ni remise à contrôler, ni essai qui lit.
    /// </summary>
    public static async Task<bool> IsBlockedAtNight(CvIaDbContext db, Guid sourceId, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<bool>($"""
            SELECT EXISTS (
                SELECT 1
                FROM source_readings r
                JOIN source_reading_completed_steps e ON e.reading_id = r.id AND e.outcome = 'refused' AND e.reason = 'blocked'
                WHERE r.source_id = {sourceId}
                  AND NOT EXISTS (SELECT 1 FROM job_source_states s
                                  WHERE s.source_id = r.source_id AND s.step = 'to_check' AND s.requested_at >= e.completed_at)
                  AND NOT EXISTS (SELECT 1 FROM job_source_trials t
                                  WHERE t.source_id = r.source_id AND t.read_count > 0 AND t.requested_at > e.completed_at)
            ) AS "Value"
            """).ToListAsync(cancellationToken))[0];

    /// <summary>
    /// Le site a refusé au dernier essai qui dit quelque chose. Un essai qui n'a rien lu sans être refusé (site muet, trop lent) ne lève pas
    /// un refus.
    /// </summary>
    public static async Task<bool> IsSiteBlocked(CvIaDbContext db, Guid sourceId, int revision, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<bool>($"""
            SELECT COALESCE((
                SELECT x.blocked
                FROM (
                    SELECT t.requested_at, t.job_id, t.read_count,
                           COALESCE(t.preview->>'failure' = 'blocked', FALSE)
                               OR COALESCE(t.preview->'refused' @> {BlockedPage}::jsonb, FALSE) AS blocked
                    FROM job_source_trials t
                    WHERE t.source_id = {sourceId} AND t.revision = {revision} AND t.preview IS NOT NULL
                ) x
                WHERE x.blocked OR x.read_count > 0
                ORDER BY x.requested_at DESC, x.job_id DESC
                LIMIT 1), FALSE) AS "Value"
            """).ToListAsync(cancellationToken))[0];
}