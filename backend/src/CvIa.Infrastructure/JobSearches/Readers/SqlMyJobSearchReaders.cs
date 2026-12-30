using CvIa.Application.JobSearches.Queries.GetMyJobSearch;
using CvIa.Application.JobSearches.Queries.ListMyJobSearches;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.JobSearches.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobSearches.Readers;

/// <summary>UC-096 : la recherche avec la fin de sa tâche, puis ses offres. SQL paramétré, filtré par le compte du jeton dans chaque table.</summary>
internal sealed class SqlMyJobSearchReader(CvIaDbContext db) : IMyJobSearchReader
{
    public async Task<JobSearchReadModel?> Find(Guid userId, Guid searchId, CancellationToken cancellationToken)
    {
        var searches = await db.Database.SqlQuery<SearchRow>($"""
            SELECT s.query::text AS query, s.requested_at AS requested_at, c.outcome AS outcome, c.error_code AS error_code
            FROM job_searches s
            LEFT JOIN ai_job_completed_steps c ON c.job_id = s.job_id AND c.user_id = {userId}
            WHERE s.id = {searchId} AND s.user_id = {userId}
            """).ToListAsync(cancellationToken);
        if (searches.SingleOrDefault() is not { } search)
        {
            return null;
        }

        var offers = await db.Database.SqlQuery<OfferRow>($"""
            SELECT r.id AS id, r.position AS position, r.posting::text AS posting, r.level AS level, r.reason AS reason, o.id IS NOT NULL AS is_opened
            FROM job_search_results r
            LEFT JOIN job_offers o ON o.id = r.id AND o.user_id = {userId}
            WHERE r.search_id = {searchId} AND r.user_id = {userId}
            """).OrderBy(row => row.Position).ToListAsync(cancellationToken);
        var query = JobSearchJson.Deserialize<JobSearchQuery>(search.Query);
        var status = JobSearchStatus.Of(search.Outcome);
        var asked = JobSearchRules.PriceOf(query.Offers);
        var price = status == JobSearchStatus.Searching ? asked : JobSearchRules.PriceOf(offers.Count);
        return new JobSearchReadModel(
            searchId, query.Job, query.Town, query.CountryCode, query.IsRemote, query.From, query.To, query.TailoredCvId, status,
            search.ErrorCode, search.RequestedAt, query.Offers, price, asked - price, offers.Select(ToOffer).ToList());
    }

    private static FoundOfferReadModel ToOffer(OfferRow row)
    {
        var posting = JobSearchJson.Deserialize<JobPosting>(row.Posting);
        return new FoundOfferReadModel(
            row.Id, posting.Title, posting.Company, posting.Location, posting.IsRemote,
            posting.IsShort ? posting.Text : posting.Text[..JobPosting.ShortText].TrimEnd() + "…",
            posting.IsShort, posting.Url, posting.Source, posting.PostedOn, row.Level, row.Reason, row.IsOpened);
    }

    private sealed class SearchRow
    {
        public string Query { get; set; } = "";
        public DateTimeOffset RequestedAt { get; set; }
        public string? Outcome { get; set; }
        public string? ErrorCode { get; set; }
    }

    private sealed class OfferRow
    {
        public Guid Id { get; set; }
        public int Position { get; set; }
        public string Posting { get; set; } = "";
        public string? Level { get; set; }
        public string Reason { get; set; } = "";
        public bool IsOpened { get; set; }
    }
}

/// <summary>UC-096 R11 : les recherches du candidat, la plus récente d'abord.</summary>
internal sealed class SqlMyJobSearchesReader(CvIaDbContext db) : IMyJobSearchesReader
{
    public async Task<IReadOnlyList<JobSearchSummary>> List(Guid userId, int limit, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT s.id AS id, s.query->>'job' AS job, s.query->>'town' AS town,
                   s.query->>'countryCode' AS country_code, coalesce((s.query->>'isRemote')::boolean, false) AS is_remote, s.requested_at AS requested_at,
                   c.outcome AS outcome, c.error_code AS error_code,
                   (SELECT count(*)::int FROM job_search_results r WHERE r.search_id = s.id AND r.user_id = {userId}) AS offer_count
            FROM job_searches s
            LEFT JOIN ai_job_completed_steps c ON c.job_id = s.job_id AND c.user_id = {userId}
            WHERE s.user_id = {userId}
            ORDER BY s.requested_at DESC
            LIMIT {limit}
            """).ToListAsync(cancellationToken);
        return rows.Select(row => new JobSearchSummary(
            row.Id, row.Job, row.Town, row.CountryCode, row.IsRemote, JobSearchStatus.Of(row.Outcome), row.ErrorCode, row.OfferCount, row.RequestedAt)).ToList();
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public string Job { get; set; } = "";
        public string Town { get; set; } = "";
        public string CountryCode { get; set; } = "";
        public bool IsRemote { get; set; }
        public DateTimeOffset RequestedAt { get; set; }
        public string? Outcome { get; set; }
        public string? ErrorCode { get; set; }
        public int OfferCount { get; set; }
    }
}

internal static class JobSearchStatus
{
    public const string Searching = "searching";

    public static string Of(string? outcome) => outcome switch
    {
        null => Searching,
        AiJobCompletedStepRecordConfiguration.Failed => "failed",
        _ => "ready",
    };
}