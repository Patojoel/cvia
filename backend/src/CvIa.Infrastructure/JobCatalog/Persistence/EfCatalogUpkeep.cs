using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Persistence;

/// <summary>
/// Le ménage, par lots de 500. Une page porte une annonce quand sa dernière lecture la désigne. Des données publiques, sans
/// propriétaire : aucun filtre <c>user_id</c>. Les listes des candidats qui vieillissent le sont pour tous les comptes. Aucune table n'est verrouillée : les recherches continuent.
/// </summary>
internal sealed class EfCatalogUpkeep(CvIaDbContext db) : ICatalogUpkeep
{
    private const int Batch = 500;
    private const int SilentNights = 7;
    private const int StoppedDays = 7;
    private const int ReadingDays = 60;
    private const int ForgottenNights = 30;
    private const int TrialDays = 90;
    private const int ObtainedDays = 60;
    private const int EmptySearchDays = 60;

    public Task<int> Sweep(CatalogSweep sweep, DateOnly night, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var silentSince = night.AddDays(-SilentNights);
        var stoppedBefore = at.AddDays(-StoppedDays);
        var oldNight = night.AddDays(-ReadingDays);
        var forgotten = night.AddDays(-ForgottenNights);
        var oldTrial = at.AddDays(-TrialDays);
        var oldObtained = at.AddDays(-ObtainedDays);
        var oldSearch = night.AddDays(-EmptySearchDays);
        return db.Database.ExecuteSqlAsync(sweep switch
        {
            // Écartée : aussitôt. Arrêtée : 7 jours. Sinon, 7 nuits sans que la liste ait été lue.
            CatalogSweep.UnreadPages => $"""
                DELETE FROM source_pages WHERE id IN (
                    SELECT p.id
                    FROM job_sources s
                    JOIN LATERAL (
                        SELECT c.step, c.completed_at
                        FROM job_source_completed_steps c
                        WHERE c.source_id = s.id AND c.outcome = 'confirmed'
                        ORDER BY c.completed_at DESC, c.state_id DESC
                        LIMIT 1) st ON TRUE
                    JOIN source_pages p ON p.source_id = s.id
                    WHERE st.step = 'discarded'
                       OR (st.step = 'stopped' AND st.completed_at <= {stoppedBefore})
                       OR (st.step <> 'stopped'
                           AND EXISTS (SELECT 1 FROM source_pages o WHERE o.source_id = s.id AND o.first_seen_on <= {silentSince})
                           AND NOT EXISTS (SELECT 1 FROM source_readings r
                                           JOIN source_reading_counts n ON n.reading_id = r.id AND n.kind = 'listed'
                                           WHERE r.source_id = s.id AND r.night > {silentSince}))
                    LIMIT {Batch})
                """,
            // Comptée « retirée » sur la lecture de cette nuit d'une source qui la portait, s'il y en a une. Les pages qui la copiaient
            // seront relues pour elles-mêmes : la première lue avait peut-être une date trop courte.
            CatalogSweep.ExpiredPostings => $"""
                WITH gone AS (
                    SELECT id FROM job_postings WHERE visible_until < {night} LIMIT {Batch}),
                counted AS (
                    INSERT INTO source_reading_counts (reading_id, kind, number)
                    SELECT a.reading_id, 'removed', count(*)::int
                    FROM (
                        SELECT (SELECT g.id FROM source_page_readings x
                                JOIN source_pages p ON p.id = x.page_id
                                JOIN source_readings g ON g.source_id = p.source_id AND g.night = {night}
                                WHERE x.posting_id = gone.id
                                LIMIT 1) AS reading_id
                        FROM gone) a
                    WHERE a.reading_id IS NOT NULL
                    GROUP BY a.reading_id
                    ON CONFLICT (reading_id, kind) DO UPDATE SET number = source_reading_counts.number + excluded.number),
                copies AS (
                    DELETE FROM source_page_readings WHERE page_id IN (
                        SELECT x.page_id FROM source_page_readings x
                        WHERE x.posting_id IN (SELECT id FROM gone) AND x.reason = {PageOutcomes.Copy}
                          AND NOT EXISTS (SELECT 1 FROM source_page_readings n WHERE n.page_id = x.page_id AND n.night > x.night)))
                DELETE FROM job_postings WHERE id IN (SELECT id FROM gone)
                """,
            // Celles qui n'ont plus que des copies partent aussi : chaque copie sera relue pour elle-même.
            CatalogSweep.OrphanPostings => $"""
                WITH gone AS (
                    SELECT j.id
                    FROM job_postings j
                    WHERE NOT EXISTS (
                        SELECT 1 FROM source_page_readings r
                        WHERE r.posting_id = j.id AND r.reason IS DISTINCT FROM {PageOutcomes.Copy}
                          AND NOT EXISTS (SELECT 1 FROM source_page_readings n WHERE n.page_id = r.page_id AND n.night > r.night))
                    LIMIT {Batch}),
                copies AS (
                    DELETE FROM source_page_readings WHERE page_id IN (
                        SELECT x.page_id FROM source_page_readings x
                        WHERE x.posting_id IN (SELECT id FROM gone) AND x.reason = {PageOutcomes.Copy}
                          AND NOT EXISTS (SELECT 1 FROM source_page_readings n WHERE n.page_id = x.page_id AND n.night > x.night)))
                DELETE FROM job_postings WHERE id IN (SELECT id FROM gone)
                """,
            // La dernière lecture d'une page reste, et les échecs du même contenu : trois la laissent de côté.
            CatalogSweep.OldPageReadings => $"""
                DELETE FROM source_page_readings WHERE (page_id, night) IN (
                    SELECT r.page_id, r.night
                    FROM source_page_readings r
                    JOIN source_pages p ON p.id = r.page_id
                    WHERE r.night < {oldNight}
                      AND EXISTS (SELECT 1 FROM source_page_readings n WHERE n.page_id = r.page_id AND n.night > r.night)
                      AND NOT (r.outcome = 'failed' AND r.list_hash = p.list_hash)
                    LIMIT {Batch})
                """,
            // Une page retirée par l'administrateur, refusée par le site ou laissée de côté après trois échecs n'est pas oubliée.
            CatalogSweep.ForgottenPages => $"""
                DELETE FROM source_pages WHERE id IN (
                    SELECT p.id
                    FROM source_pages p
                    LEFT JOIN LATERAL (
                        SELECT x.outcome, x.reason, x.posting_id
                        FROM source_page_readings x
                        WHERE x.page_id = p.id
                        ORDER BY x.night DESC
                        LIMIT 1) r ON TRUE
                    WHERE p.last_seen_on <= {forgotten}
                      AND r.posting_id IS NULL
                      AND r.outcome IS DISTINCT FROM 'removed' AND r.reason IS DISTINCT FROM {PageOutcomes.Refused}
                      AND (SELECT count(*) FROM source_page_readings f
                           WHERE f.page_id = p.id AND f.outcome = 'failed' AND f.list_hash = p.list_hash) < 3
                    LIMIT {Batch})
                """,
            // La dernière lecture réussie et les échecs qui la suivent restent : le suivi les montre.
            CatalogSweep.OldReadings => $"""
                DELETE FROM source_readings WHERE id IN (
                    SELECT r.id
                    FROM source_readings r
                    WHERE r.night < {oldNight}
                      AND EXISTS (SELECT 1 FROM source_readings g
                                  JOIN source_reading_counts n ON n.reading_id = g.id AND n.kind = 'listed'
                                  WHERE g.source_id = r.source_id AND g.night > r.night)
                    LIMIT {Batch})
                """,
            // Restent : le dernier, le dernier terminé (l'activation le juge) et le dernier qui dit un refus ou une lecture.
            CatalogSweep.OldTrials => $"""
                DELETE FROM job_source_trials WHERE job_id IN (
                    SELECT t.job_id
                    FROM job_source_trials t
                    WHERE t.requested_at < {oldTrial}
                      AND t.job_id NOT IN (
                          SELECT DISTINCT ON (a.source_id) a.job_id FROM job_source_trials a
                          ORDER BY a.source_id, a.requested_at DESC, a.job_id DESC)
                      AND t.job_id NOT IN (
                          SELECT DISTINCT ON (b.source_id) b.job_id FROM job_source_trials b
                          WHERE b.read_count IS NOT NULL
                          ORDER BY b.source_id, b.requested_at DESC, b.job_id DESC)
                      AND t.job_id NOT IN (
                          SELECT DISTINCT ON (c.source_id) c.job_id FROM job_source_trials c
                          WHERE c.read_count > 0 OR c.preview->>'failure' = 'blocked'
                             OR c.preview->'refused' @> jsonb_build_array(jsonb_build_object('reason', 'blocked'))
                          ORDER BY c.source_id, c.requested_at DESC, c.job_id DESC)
                    LIMIT {Batch})
                """,
            CatalogSweep.ForgottenObtained => $"""
                DELETE FROM obtained_postings WHERE (user_id, fingerprint) IN (
                    SELECT o.user_id, o.fingerprint
                    FROM obtained_postings o
                    WHERE o.obtained_at < {oldObtained}
                      AND NOT EXISTS (SELECT 1 FROM job_posting_fingerprints f WHERE f.fingerprint = o.fingerprint)
                    LIMIT {Batch})
                """,
            CatalogSweep.OldEmptySearches => $"""
                DELETE FROM empty_searches WHERE id IN (SELECT id FROM empty_searches WHERE searched_on < {oldSearch} LIMIT {Batch})
                """,
            _ => throw new ArgumentOutOfRangeException(nameof(sweep)),
        }, cancellationToken);
    }

    public async Task RemoveSourcePostings(Guid sourceId, CancellationToken cancellationToken)
    {
        // Une écriture de la nuit en cours finit d'abord ; les suivantes verront la source écartée.
        await db.Database.SqlQuery<Guid>($"""SELECT id AS "Value" FROM job_sources WHERE id = {sourceId} FOR UPDATE""")
            .ToListAsync(cancellationToken);
        while (await db.Database.ExecuteSqlAsync($"""
            WITH gone AS (
                SELECT DISTINCT r.posting_id AS id
                FROM source_pages p
                JOIN source_page_readings r ON r.page_id = p.id
                WHERE p.source_id = {sourceId} AND r.posting_id IS NOT NULL
                  AND NOT EXISTS (SELECT 1 FROM source_page_readings n WHERE n.page_id = r.page_id AND n.night > r.night)
                  AND (r.reason IS DISTINCT FROM {PageOutcomes.Copy}
                       OR NOT EXISTS (
                           SELECT 1 FROM source_page_readings o
                           JOIN source_pages q ON q.id = o.page_id
                           WHERE o.posting_id = r.posting_id AND q.source_id <> {sourceId}
                             AND NOT EXISTS (SELECT 1 FROM source_page_readings m WHERE m.page_id = o.page_id AND m.night > o.night)))
                LIMIT {Batch}),
            copies AS (
                DELETE FROM source_page_readings WHERE page_id IN (
                    SELECT x.page_id
                    FROM source_page_readings x
                    JOIN source_pages q ON q.id = x.page_id
                    WHERE x.posting_id IN (SELECT id FROM gone) AND q.source_id <> {sourceId}
                      AND NOT EXISTS (SELECT 1 FROM source_page_readings n WHERE n.page_id = x.page_id AND n.night > x.night)))
            DELETE FROM job_postings WHERE id IN (SELECT id FROM gone)
            """, cancellationToken) > 0)
        {
        }

        while (await db.Database.ExecuteSqlAsync(
            $"DELETE FROM source_pages WHERE id IN (SELECT id FROM source_pages WHERE source_id = {sourceId} LIMIT {Batch})",
            cancellationToken) > 0)
        {
        }
    }

    public async Task<bool> Merge(Guid keptId, Guid otherId, DateOnly night, CancellationToken cancellationToken)
    {
        var held = await db.Database.SqlQuery<Guid>(
                $"""SELECT id AS "Value" FROM job_postings WHERE id IN ({keptId}, {otherId}) FOR UPDATE""")
            .ToListAsync(cancellationToken);
        if (held.Count != 2)
        {
            return false;
        }

        await db.Database.ExecuteSqlAsync(
            $"UPDATE job_posting_fingerprints SET posting_id = {keptId} WHERE posting_id = {otherId}", cancellationToken);
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO source_reading_counts (reading_id, kind, number)
            SELECT g.id, 'duplicate', 1
            FROM source_page_readings x
            JOIN source_pages p ON p.id = x.page_id
            JOIN source_readings g ON g.source_id = p.source_id AND g.night = {night}
            WHERE x.posting_id = {otherId}
            LIMIT 1
            ON CONFLICT (reading_id, kind) DO UPDATE SET number = source_reading_counts.number + 1
            """, cancellationToken);
        await db.Database.ExecuteSqlAsync($"""
            UPDATE source_page_readings r
            SET posting_id = {keptId}, reason = 'copy'
            WHERE r.posting_id = {otherId}
              AND NOT EXISTS (SELECT 1 FROM source_page_readings n WHERE n.page_id = r.page_id AND n.night > r.night)
            """, cancellationToken);
        await db.Database.ExecuteSqlAsync($"DELETE FROM job_postings WHERE id = {otherId}", cancellationToken);
        return true;
    }

    public async Task ClosePage(Guid readingId, Guid pageId, CancellationToken cancellationToken)
    {
        var last = await db.SourcePageReadings.AsNoTracking()
            .Where(r => r.PageId == pageId)
            .OrderByDescending(r => r.Night)
            .Select(r => new { r.PostingId, r.Reason })
            .FirstOrDefaultAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync($"DELETE FROM source_pages WHERE id = {pageId}", cancellationToken);
        if (last is not { PostingId: { } postingId } || last.Reason == PageOutcomes.Copy)
        {
            return;
        }

        await db.Database.ExecuteSqlAsync($"""
            DELETE FROM source_page_readings WHERE page_id IN (
                SELECT x.page_id FROM source_page_readings x
                WHERE x.posting_id = {postingId} AND x.reason = {PageOutcomes.Copy}
                  AND NOT EXISTS (SELECT 1 FROM source_page_readings n WHERE n.page_id = x.page_id AND n.night > x.night))
            """, cancellationToken);
        await db.JobPostings.Where(p => p.Id == postingId).ExecuteDeleteAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO source_reading_counts (reading_id, kind, number) VALUES ({readingId}, 'removed', 1)
            ON CONFLICT (reading_id, kind) DO UPDATE SET number = source_reading_counts.number + 1
            """, cancellationToken);
    }

    public async Task<(int ActiveSources, int OpenPostings)> Figures(
        string countryCode, DateOnly today, Guid? exceptSourceId, CancellationToken cancellationToken)
    {
        var figures = (await db.Database.SqlQuery<CountryFigures>($"""
            SELECT (SELECT count(*)::int
                    FROM job_sources s
                    JOIN LATERAL (
                        SELECT c.step
                        FROM job_source_completed_steps c
                        WHERE c.source_id = s.id AND c.outcome = 'confirmed'
                        ORDER BY c.completed_at DESC, c.state_id DESC
                        LIMIT 1) st ON TRUE
                    WHERE s.country_code = {countryCode} AND st.step = 'active' AND s.id IS DISTINCT FROM {exceptSourceId}::uuid)
                       AS sources,
                   (SELECT count(*)::int FROM job_postings WHERE country_code = {countryCode} AND visible_until >= {today}) AS postings
            """).ToListAsync(cancellationToken))[0];
        return (figures.Sources, figures.Postings);
    }

    private sealed record CountryFigures(int Sources, int Postings);
}