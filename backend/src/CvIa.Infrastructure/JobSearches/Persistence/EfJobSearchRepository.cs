using CvIa.Domain.Cv;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobSearches.Persistence;

/// <summary>Une recherche et ses offres s'insèrent (INSERT strict : un id déjà pris donne 409) et ne changent plus.</summary>
internal sealed class EfJobSearchRepository(CvIaDbContext db) : IJobSearchRepository
{
    public async Task<JobSearch?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken) =>
        ToSearch(await db.JobSearches.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id && s.UserId == userId, cancellationToken));

    public async Task<JobSearch?> FindLatest(Guid userId, string queryHash, DateTimeOffset since, CancellationToken cancellationToken) =>
        ToSearch(await db.JobSearches.AsNoTracking()
            .Where(s => s.UserId == userId && s.QueryHash == queryHash && s.RequestedAt >= since)
            .OrderByDescending(s => s.RequestedAt)
            .FirstOrDefaultAsync(cancellationToken));

    public async Task<Guid?> FindLatestWithOffers(Guid userId, string queryHash, CancellationToken cancellationToken) =>
        await db.JobSearches.AsNoTracking()
            .Where(s => s.UserId == userId && s.QueryHash == queryHash
                && db.JobSearchResults.Any(r => r.UserId == userId && r.SearchId == s.Id))
            .OrderByDescending(s => s.RequestedAt)
            .Select(s => (Guid?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<JobSearchTask>> ListTasks(Guid userId, Guid searchId, CancellationToken cancellationToken) =>
        await db.JobSearchTasks.AsNoTracking()
            .Where(t => t.UserId == userId && t.SearchId == searchId)
            .OrderBy(t => t.RequestedAt)
            .ThenBy(t => t.JobId)
            .Select(t => new JobSearchTask(t.JobId, t.UserId, t.SearchId, t.Purpose, t.RequestedAt))
            .ToListAsync(cancellationToken);

    public Task AddTask(JobSearchTask task, CancellationToken cancellationToken)
    {
        db.JobSearchTasks.Add(new JobSearchTaskRecord
        {
            JobId = task.JobId,
            UserId = task.UserId,
            SearchId = task.SearchId,
            Purpose = task.Purpose,
            RequestedAt = task.RequestedAt,
        });
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<JobSearchResult>> ListResults(Guid userId, Guid searchId, CancellationToken cancellationToken) =>
        (await db.JobSearchResults.AsNoTracking()
            .Where(r => r.UserId == userId && r.SearchId == searchId)
            .OrderBy(r => r.Position)
            .ToListAsync(cancellationToken)).Select(ToResult).ToList();

    public Task SetFits(Guid userId, Guid searchId, IReadOnlyList<(Guid ResultId, OfferFit Fit)> fits, CancellationToken cancellationToken)
    {
        Guid[] ids = [.. fits.Select(f => f.ResultId)];
        string[] levels = [.. fits.Select(f => f.Fit.Level)];
        string[] reasons = [.. fits.Select(f => f.Fit.Reason)];
        return db.Database.ExecuteSqlAsync($"""
            UPDATE job_search_results r
            SET level = f.level, reason = f.reason
            FROM unnest({ids}, {levels}, {reasons}) AS f(id, level, reason)
            WHERE r.id = f.id AND r.search_id = {searchId} AND r.user_id = {userId}
            """, cancellationToken);
    }

    public Task LockAccount(Guid userId, CancellationToken cancellationToken)
    {
        var account = $"job-search:{userId}";
        return BoundedLock.Take(
            db,
            () => db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({account}, 0))", cancellationToken),
            cancellationToken);
    }

    public async Task<JobSearchCounts> Count(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var day = now - JobSearchRules.Day;
        var month = now - JobSearchRules.Month;
        // Partie chez le fournisseur et en cours, une recherche compte pour les offres qu'elle demande ; complétée ailleurs et en cours, pour
        // le total visé, sans compter deux fois ce qui est donné ; les autres, pour ce qu'elles ont donné. Une recherche complétée ailleurs
        // se compte au jour de la demande, même faite sur une ancienne : de la fenêtre, elle ne compte alors que ce qu'elle a ajouté.
        var rows = await db.Database.SqlQuery<CountsRow>($"""
            SELECT count(*) FILTER (WHERE s.requested_at >= {day})::int AS in_day,
                   count(*) FILTER (WHERE t.requested_at >= {day} AND f.outcome = {AiJobCompletedStepRecordConfiguration.Failed})::int AS empty_in_day,
                   coalesce(sum(CASE
                       WHEN t.job_id IS NOT NULL AND f.job_id IS NULL AND t.purpose = {JobSearchPurposes.Elsewhere}
                           THEN coalesce((s.query->>'offers')::int, {JobSearchRules.FewestOffers})
                       WHEN t.job_id IS NOT NULL AND f.job_id IS NULL
                           THEN (CASE WHEN r.given < {JobSearchRules.FewestOffers} THEN {JobSearchRules.FewestOffers}
                                      ELSE {JobSearchRules.MostOffers} END)
                                - (CASE WHEN s.requested_at >= {month} THEN 0 ELSE r.given END)
                       WHEN s.requested_at >= {month} THEN r.given
                       ELSE r.added
                   END), 0)::int AS offers_in_month,
                   count(*) FILTER (WHERE t.requested_at >= {day} AND t.job_id IS NOT NULL AND f.job_id IS NULL)::int AS pending_in_day,
                   count(*) FILTER (WHERE t.requested_at >= {month} AND f.error_code = {NoJobFound.ErrorCode})::int AS empty_in_month
            FROM job_searches s
            LEFT JOIN job_search_tasks t ON t.search_id = s.id AND t.user_id = {userId}
                AND t.purpose IN ({JobSearchPurposes.Elsewhere}, {JobSearchPurposes.Complete})
            LEFT JOIN ai_job_completed_steps f ON f.job_id = t.job_id AND f.user_id = {userId}
            CROSS JOIN LATERAL (
                SELECT count(*)::int AS given, count(*) FILTER (WHERE x.posting->>'sheet' IS NULL)::int AS added
                FROM job_search_results x
                WHERE x.search_id = s.id AND x.user_id = {userId}
            ) r
            WHERE s.user_id = {userId} AND (s.requested_at >= {month} OR t.requested_at >= {month})
            """).ToListAsync(cancellationToken);
        return new JobSearchCounts(rows[0].InDay, rows[0].EmptyInDay, rows[0].OffersInMonth, rows[0].PendingInDay, rows[0].EmptyInMonth);
    }

    public Task ForgetReasons(Guid userId, CancellationToken cancellationToken) =>
        db.JobSearchResults.Where(r => r.UserId == userId && r.Reason != "").ExecuteUpdateAsync(set => set.SetProperty(r => r.Reason, ""), cancellationToken);

    public async Task<IReadOnlySet<string>> KnownUrls(Guid userId, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<string>($"""
            SELECT r.posting->>'url' AS "Value"
            FROM job_search_results r
            WHERE r.user_id = {userId}
            UNION ALL
            SELECT o.posting->>'url'
            FROM job_alert_offers o
            JOIN job_alerts a ON a.id = o.alert_id AND a.user_id = {userId}
            WHERE o.user_id = {userId}
              AND (o.level = {OfferFitLevels.VeryClose} OR (o.level = {OfferFitLevels.Close} AND a.min_level = {OfferFitLevels.Close}))
            """).ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);

    public Task Add(JobSearch search, CancellationToken cancellationToken)
    {
        db.JobSearches.Add(new JobSearchRecord
        {
            Id = search.Id,
            UserId = search.UserId,
            Query = JobSearchJson.Serialize(search.Query),
            QueryHash = search.QueryHash,
            RequestedAt = search.RequestedAt,
        });
        return Task.CompletedTask;
    }

    public async Task AddResults(JobSearch search, IReadOnlyList<JobSearchResult> results, CancellationToken cancellationToken)
    {
        var written = await db.JobSearchResults.CountAsync(r => r.UserId == search.UserId && r.SearchId == search.Id, cancellationToken);
        db.JobSearchResults.AddRange(results.Select((result, position) => new JobSearchResultRecord
        {
            Id = result.Id,
            UserId = search.UserId,
            SearchId = search.Id,
            Position = written + position,
            Posting = JobSearchJson.Serialize(result.Posting),
            Level = result.Fit?.Level,
            Reason = result.Fit?.Reason ?? "",
        }));
    }

    public async Task<JobSearchResult?> FindResult(Guid userId, Guid searchId, Guid resultId, CancellationToken cancellationToken)
    {
        var record = await db.JobSearchResults.AsNoTracking()
            .SingleOrDefaultAsync(r => r.Id == resultId && r.SearchId == searchId && r.UserId == userId, cancellationToken);
        return record is null ? null : ToResult(record);
    }

    private static JobSearchResult ToResult(JobSearchResultRecord record) => new(
        record.Id, JobSearchJson.Deserialize<JobPosting>(record.Posting), record.Level is null ? null : new OfferFit(record.Level, record.Reason));

    private sealed class CountsRow
    {
        public int InDay { get; set; }
        public int EmptyInDay { get; set; }
        public int OffersInMonth { get; set; }
        public int PendingInDay { get; set; }
        public int EmptyInMonth { get; set; }
    }

    private static JobSearch? ToSearch(JobSearchRecord? record) => record is null
        ? null
        : JobSearch.Restore(
            record.Id, record.UserId, JobSearchJson.Deserialize<JobSearchQuery>(record.Query), record.QueryHash, record.RequestedAt);
}