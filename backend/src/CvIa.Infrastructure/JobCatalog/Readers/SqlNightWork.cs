using System.Globalization;

using CvIa.Application.JobCatalog.Night;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Readers;

/// <summary>Des sites et des annonces publics, sans propriétaire : aucun filtre <c>user_id</c>.</summary>
internal sealed class SqlNightWork(CvIaDbContext db, ISourceFiguresReader figures) : INightWork
{
    /// <summary>De quoi couvrir une journée de recrutement d'un gros employeur, sans jamais comparer une foule.</summary>
    private const int MostPerLanguage = 20;

    // Sous toute date de liste gardée : une page sans date passe après les autres.
    private static readonly DateOnly NoDate = new(1999, 1, 1);

    public async Task<IReadOnlyList<NightSource>> ActiveSources(CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<NightSource>($"""
            SELECT s.id AS id, s.country_code AS country_code, c.position AS position, a.list_url AS list_url, a.mode AS mode,
                   a.platform AS platform, a.link_filter AS link_filter, a.request_body AS request_body, a.revision AS revision
            FROM job_sources s
            JOIN prepared_countries c ON c.country_code = s.country_code
            JOIN job_source_accesses a ON a.source_id = s.id
            JOIN LATERAL (
                SELECT d.step
                FROM job_source_completed_steps d
                WHERE d.source_id = s.id AND d.outcome = 'confirmed'
                ORDER BY d.completed_at DESC, d.state_id DESC
                LIMIT 1) st ON TRUE
            WHERE st.step = {SourceSteps.Active} AND a.list_url IS NOT NULL AND a.mode IS NOT NULL
            ORDER BY c.position, s.id
            """).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PendingPage>> PendingPages(
        Guid sourceId, DateOnly night, PendingPage? after, int take, CancellationToken cancellationToken) =>
        await Pending(sourceId, night, after, take).ToListAsync(cancellationToken);

    public Task<int> CountPendingPages(Guid sourceId, DateOnly night, CancellationToken cancellationToken) =>
        Pending(sourceId, night, after: null, int.MaxValue).CountAsync(cancellationToken);

    public Task<DateOnly?> FirstSeenOn(Guid sourceId, CancellationToken cancellationToken) =>
        db.SourcePages.Where(p => p.SourceId == sourceId).MinAsync(p => (DateOnly?)p.FirstSeenOn, cancellationToken);

    public async Task<bool> IsStillRefusing(Guid sourceId, DateOnly night, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<bool>($"""
            SELECT COALESCE((
                    SELECT s.reason = {PageOutcomes.Refused}
                    FROM source_readings r
                    LEFT JOIN source_reading_completed_steps s ON s.reading_id = r.id
                    WHERE r.source_id = {sourceId} AND r.night < {night}
                    ORDER BY r.night DESC
                    LIMIT 1), FALSE)
                AND NOT EXISTS (
                    SELECT 1
                    FROM source_page_readings x
                    JOIN source_pages p ON p.id = x.page_id
                    WHERE p.source_id = {sourceId} AND x.night = {night} AND x.outcome <> {PageOutcomes.Failed}) AS "Value"
            """).ToListAsync(cancellationToken))[0];

    public async Task<string?> KnownPage(Guid sourceId, DateOnly night, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<string>($"""
            SELECT p.url AS "Value"
            FROM source_pages p
            JOIN LATERAL (
                SELECT x.outcome
                FROM source_page_readings x
                WHERE x.page_id = p.id
                ORDER BY x.night DESC
                LIMIT 1) r ON r.outcome = {PageOutcomes.Kept}
            WHERE p.source_id = {sourceId} AND p.last_seen_on = {night}
            ORDER BY random()
            LIMIT 1
            """).ToListAsync(cancellationToken)).SingleOrDefault();

    public async Task<NightAiCalls> AiCalls(
        DateOnly night, DateTimeOffset from, DateTimeOffset until, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<NightAiCalls>($"""
            SELECT count(*) FILTER (WHERE c.action = 'posting.read')::int AS readings,
                   count(*) FILTER (WHERE c.action = 'trade.classify')::int AS classifications
            FROM ai_calls c
            WHERE c.called_at >= {from} AND c.called_at < {until}
              AND (c.action = 'trade.classify'
                   OR (c.action = 'posting.read' AND c.job_id IN (SELECT r.id FROM source_readings r WHERE r.night = {night})))
            """).ToListAsync(cancellationToken))[0];

    public async Task<IReadOnlyList<OpenReading>> OpenReadings(DateOnly night, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<OpenReading>($"""
            SELECT r.id AS id, r.source_id AS source_id
            FROM source_readings r
            WHERE r.night = {night}
              AND NOT EXISTS (SELECT 1 FROM source_reading_completed_steps s WHERE s.reading_id = r.id)
            """).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<UntradedPosting>> UntradedPostings(
        DateOnly since, Guid after, int take, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<UntradedPosting>($"""
            SELECT p.id AS id, t.sheet ->> 'title' AS title, o.source_id AS source_id
            FROM job_posting_contents t
            JOIN job_postings p ON p.id = t.posting_id
            JOIN LATERAL (
                SELECT g.source_id
                FROM source_page_readings r
                JOIN source_pages g ON g.id = r.page_id
                WHERE r.posting_id = p.id
                ORDER BY (r.reason = {PageOutcomes.Copy}) IS TRUE, g.id
                LIMIT 1) o ON TRUE
            WHERE t.added_on >= {since} AND p.id > {after}
              AND NOT EXISTS (SELECT 1 FROM unnest(p.search_words) w WHERE w LIKE 'trade:%')
            ORDER BY p.id
            LIMIT {take}
            """).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Trade>> Trades(CancellationToken cancellationToken) =>
        await db.Trades.AsNoTracking()
            .OrderBy(t => t.Code)
            .Select(t => new Trade(t.Code, t.NameFr, t.NameEn))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MissingPage>> MissingPages(
        Guid sourceId, DateOnly night, Guid after, int take, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<MissingPage>($"""
            SELECT p.id AS id, p.url AS url, (r.reason = {PageOutcomes.Refused}) IS TRUE AS is_refused
            FROM source_pages p
            JOIN LATERAL (
                SELECT x.posting_id, x.reason
                FROM source_page_readings x
                WHERE x.page_id = p.id
                ORDER BY x.night DESC
                LIMIT 1) r ON r.posting_id IS NOT NULL
            WHERE p.source_id = {sourceId} AND p.last_seen_on < {night} AND p.id > {after}
              AND EXISTS (SELECT 1 FROM source_readings g
                          JOIN source_reading_counts n ON n.reading_id = g.id AND n.kind = 'listed'
                          WHERE g.source_id = {sourceId} AND g.night = {night})
              AND NOT EXISTS (SELECT 1 FROM source_readings g
                              JOIN source_reading_completed_steps e ON e.reading_id = g.id AND e.reason = {PageOutcomes.Refused}
                              WHERE g.source_id = {sourceId} AND g.night = {night})
              AND (SELECT count(*) FROM source_readings g
                   JOIN source_reading_counts n ON n.reading_id = g.id AND n.kind = 'listed'
                   WHERE g.source_id = {sourceId} AND g.night > p.last_seen_on AND g.night <= {night}) % 7 = 1
            ORDER BY p.id
            LIMIT {take}
            """).ToListAsync(cancellationToken);

    // Les groupes se lisent par leur clé, écrite avec l'annonce : jamais toutes les annonces d'un jour deux à deux.
    public async Task<IReadOnlyList<IReadOnlyList<LikePosting>>> Translations(DateOnly since, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<LikeRow>($"""
            WITH marked AS MATERIALIZED (
                SELECT p.id, p.country_code, w AS same
                FROM job_postings p CROSS JOIN LATERAL unnest(p.search_words) w
                WHERE w LIKE 'same:%'),
            faces AS (
                SELECT DISTINCT m.country_code, m.same
                FROM marked m JOIN job_posting_contents c ON c.posting_id = m.id
                WHERE c.added_on >= {since}),
            members AS (
                SELECT m.country_code, m.same, m.id, p.posted_on, p.search_words, c.added_on, c.sheet ->> 'company' AS company,
                       c.sheet ->> 'deadline' AS deadline, c.sheet ->> 'language' AS language,
                       row_number() OVER (PARTITION BY m.country_code, m.same, c.sheet ->> 'language' ORDER BY c.added_on, m.id) AS rank
                FROM faces f
                JOIN marked m ON m.country_code = f.country_code AND m.same = f.same
                JOIN job_postings p ON p.id = m.id
                JOIN job_posting_contents c ON c.posting_id = m.id),
            kept AS (
                SELECT m.*, min(m.language) OVER (PARTITION BY m.country_code, m.same) AS first_language,
                       max(m.language) OVER (PARTITION BY m.country_code, m.same) AS last_language
                FROM members m
                WHERE m.rank <= {MostPerLanguage})
            SELECT k.id AS id, k.country_code || k.same AS same, k.company AS company, k.posted_on AS posted_on, k.deadline AS deadline,
                   k.language AS language, (SELECT w FROM unnest(k.search_words) w WHERE w LIKE 'town:%' LIMIT 1) AS town,
                   ARRAY(SELECT w FROM unnest(k.search_words) w WHERE w LIKE 'trade:%') AS trades, t.email AS email, t.phone AS phone
            FROM kept k
            LEFT JOIN job_posting_contacts t ON t.posting_id = k.id
            WHERE k.first_language <> k.last_language
            ORDER BY k.country_code, k.same, k.added_on, k.id
            """).ToListAsync(cancellationToken);
        return
        [
            .. rows.GroupBy(row => row.Same).Select(group => (IReadOnlyList<LikePosting>)
            [
                .. group.Select(row => new LikePosting(row.Id, new PostingFace(
                    row.Company, row.Town, row.Trades, row.PostedOn, Day(row.Deadline), row.Language,
                    new PostingContact(row.Email, row.Phone)))),
            ]),
        ];
    }

    public async Task<IReadOnlyList<FailingSource>> FailingSources(int nights, DateOnly today, CancellationToken cancellationToken)
    {
        var active = (await ActiveSources(cancellationToken)).Select(source => source.Id).ToList();
        return
        [
            .. (await figures.Read(active, today, cancellationToken))
                .Where(source => source.Value.FailedNights >= nights)
                .Select(source => new FailingSource(source.Key, source.Value.FailedNights)),
        ];
    }

    public async Task<IReadOnlyList<string>> PreparedCountries(CancellationToken cancellationToken) =>
        await db.PreparedCountries.OrderBy(c => c.Position).Select(c => c.CountryCode).ToListAsync(cancellationToken);

    private static DateOnly? Day(string? text) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;

    private sealed record LikeRow(
        Guid Id, string Same, string Company, DateOnly? PostedOn, string? Deadline, string Language, string? Town, string[] Trades,
        string? Email, string? Phone);

    // Restent à lire : jamais lue, liste changée, ou échec d'une nuit passée (3 au plus). Une annonce retirée, ou une page que le site a
    // refusée, n'est plus jamais relue. Jamais lue, ou oubliée avec l'annonce qu'elle copiait, une page se lit même sortie de la liste.
    private IQueryable<PendingPage> Pending(Guid sourceId, DateOnly night, PendingPage? after, int take)
    {
        var afterId = after?.Id;
        var afterDate = after?.ListedOn ?? NoDate;
        return db.Database.SqlQuery<PendingPage>($"""
            SELECT p.id AS id, p.url AS url, p.list_hash AS list_hash, p.listed_on AS listed_on, p.first_seen_on AS first_seen_on,
                   CASE WHEN r.outcome <> 'failed' THEN r.content_hash END AS previous_content_hash,
                   r.posting_id IS NOT NULL AS carries_posting
            FROM source_pages p
            LEFT JOIN LATERAL (
                SELECT x.night, x.list_hash, x.content_hash, x.outcome, x.reason, x.posting_id
                FROM source_page_readings x
                WHERE x.page_id = p.id
                ORDER BY x.night DESC
                LIMIT 1) r ON TRUE
            WHERE p.source_id = {sourceId}
              AND (p.last_seen_on = {night} OR r.night IS NULL
                   OR (r.outcome = {PageOutcomes.Failed} AND r.posting_id IS NULL))
              AND (r.night IS NULL
                   OR (r.outcome <> 'removed' AND r.reason IS DISTINCT FROM {PageOutcomes.Refused}
                       AND (r.list_hash <> p.list_hash
                            OR (r.outcome = 'failed' AND r.night < {night}
                                AND (SELECT count(*) FROM source_page_readings f
                                     WHERE f.page_id = p.id AND f.outcome = 'failed' AND f.list_hash = p.list_hash)
                                    < {PageOutcomes.MaxFailedNights}))))
              AND ({afterId}::uuid IS NULL OR (COALESCE(p.listed_on, {NoDate}), p.id) < ({afterDate}, {afterId}))
            ORDER BY COALESCE(p.listed_on, {NoDate}) DESC, p.id DESC
            LIMIT {take}
            """);
    }
}