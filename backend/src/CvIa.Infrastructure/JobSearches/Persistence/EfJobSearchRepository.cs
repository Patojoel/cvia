using CvIa.Domain.Cv;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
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

    public async Task<JobSearchCounts> Count(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var day = now - JobSearchRules.Day;
        var month = now - JobSearchRules.Month;
        var rows = await db.Database.SqlQuery<CountsRow>($"""
            SELECT count(*) FILTER (WHERE s.requested_at >= {day})::int AS in_day,
                   count(*) FILTER (WHERE s.requested_at >= {day} AND f.error_code = {NoJobFound.ErrorCode})::int AS empty_in_day,
                   coalesce(sum(coalesce((s.query->>'offers')::int, {JobSearchRules.FewestOffers}) / {JobSearchRules.FewestOffers}), 0)::int AS in_month
            FROM job_searches s
            LEFT JOIN ai_job_completed_steps f ON f.job_id = s.job_id AND f.user_id = {userId}
            WHERE s.user_id = {userId} AND s.requested_at >= {month}
            """).ToListAsync(cancellationToken);
        return new JobSearchCounts(rows[0].InDay, rows[0].EmptyInDay, rows[0].InMonth);
    }

    public Task ForgetReasons(Guid userId, CancellationToken cancellationToken) =>
        db.JobSearchResults.Where(r => r.UserId == userId && r.Reason != "").ExecuteUpdateAsync(set => set.SetProperty(r => r.Reason, ""), cancellationToken);

    // Un compte de recherches, tous comptes : aucun filtre user_id, rien n'en sort vers un client.
    public async Task<int> CountAllSince(DateTimeOffset since, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<int>($"""
            SELECT coalesce(sum(coalesce((s.query->>'offers')::int, {JobSearchRules.FewestOffers}) / {JobSearchRules.FewestOffers}), 0)::int AS "Value"
            FROM job_searches s
            WHERE s.requested_at >= {since}
            """).ToListAsync(cancellationToken))[0];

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
            JobId = search.JobId,
            Query = JobSearchJson.Serialize(search.Query),
            QueryHash = search.Query.Hash(),
            RequestedAt = search.RequestedAt,
        });
        return Task.CompletedTask;
    }

    public Task AddResults(JobSearch search, IReadOnlyList<JobSearchResult> results, CancellationToken cancellationToken)
    {
        db.JobSearchResults.AddRange(results.Select((result, position) => new JobSearchResultRecord
        {
            Id = result.Id,
            UserId = search.UserId,
            SearchId = search.Id,
            Position = position,
            Posting = JobSearchJson.Serialize(result.Posting),
            Level = result.Fit?.Level,
            Reason = result.Fit?.Reason ?? "",
        }));
        return Task.CompletedTask;
    }

    public async Task<JobSearchResult?> FindResult(Guid userId, Guid searchId, Guid resultId, CancellationToken cancellationToken)
    {
        var record = await db.JobSearchResults.AsNoTracking()
            .SingleOrDefaultAsync(r => r.Id == resultId && r.SearchId == searchId && r.UserId == userId, cancellationToken);
        return record is null
            ? null
            : new JobSearchResult(
                record.Id, JobSearchJson.Deserialize<JobPosting>(record.Posting), record.Level is null ? null : new OfferFit(record.Level, record.Reason));
    }

    private sealed class CountsRow
    {
        public int InDay { get; set; }
        public int EmptyInDay { get; set; }
        public int InMonth { get; set; }
    }

    private static JobSearch? ToSearch(JobSearchRecord? record) => record is null
        ? null
        : JobSearch.Restore(record.Id, record.UserId, record.JobId, JobSearchJson.Deserialize<JobSearchQuery>(record.Query), record.RequestedAt);
}