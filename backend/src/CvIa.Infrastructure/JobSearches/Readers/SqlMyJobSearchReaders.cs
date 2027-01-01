using CvIa.Application.JobSearches.Queries.GetMyJobSearch;
using CvIa.Application.JobSearches.Queries.ListMyJobSearches;
using CvIa.Domain.Cv;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.JobSearches.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobSearches.Readers;

/// <summary>UC-096, UC-121 : la recherche avec la fin de ses tâches, puis ses offres. SQL paramétré, filtré par le compte du jeton dans chaque table.</summary>
internal sealed class SqlMyJobSearchReader(CvIaDbContext db) : IMyJobSearchReader
{
    public async Task<JobSearchReadModel?> Find(Guid userId, Guid searchId, CancellationToken cancellationToken)
    {
        var searches = await db.Database.SqlQuery<SearchRow>($"""
            SELECT s.query::text AS query, s.requested_at AS requested_at, e.purpose AS elsewhere_purpose,
                   c.outcome AS outcome, c.error_code AS error_code, ranking.job_id IS NOT NULL AS has_ranking, ranking.outcome AS ranking_outcome
            FROM job_searches s
            LEFT JOIN job_search_tasks e ON e.search_id = s.id AND e.user_id = {userId}
                AND e.purpose IN ({JobSearchPurposes.Elsewhere}, {JobSearchPurposes.Complete})
            LEFT JOIN ai_job_completed_steps c ON c.job_id = e.job_id AND c.user_id = {userId}
            LEFT JOIN LATERAL (
                SELECT t.job_id, f.outcome
                FROM job_search_tasks t
                LEFT JOIN ai_job_completed_steps f ON f.job_id = t.job_id AND f.user_id = {userId}
                WHERE t.search_id = s.id AND t.user_id = {userId} AND t.purpose = {JobSearchPurposes.Rank}
                ORDER BY t.requested_at DESC, t.job_id DESC
                LIMIT 1
            ) ranking ON true
            WHERE s.id = {searchId} AND s.user_id = {userId}
            """).ToListAsync(cancellationToken);
        if (searches.SingleOrDefault() is not { } search)
        {
            return null;
        }

        // Le début de l'annonce suffit à l'écran : ni le reste du texte ni la fiche ne quittent la base.
        var rows = await db.Database.SqlQuery<OfferRow>($"""
            SELECT r.id AS id, r.position AS position,
                   (jsonb_set(r.posting, ARRAY['text'], to_jsonb(left(r.posting->>'text', {JobPosting.ShortText + 1}))) - 'sheet')::text AS posting,
                   r.posting->>'sheet' IS NOT NULL AS is_ours, r.level AS level, r.reason AS reason, o.id IS NOT NULL AS is_opened
            FROM job_search_results r
            LEFT JOIN job_offers o ON o.id = r.id AND o.user_id = {userId}
            WHERE r.search_id = {searchId} AND r.user_id = {userId}
            """).ToListAsync(cancellationToken);
        // Le tri peut arriver après les offres : l'ordre se fait à la lecture.
        var opened = rows.Where(row => row.IsOpened).Select(row => row.Id).ToHashSet();
        var results = rows.OrderBy(row => row.Position).Select(row => new JobSearchResult(
            row.Id, JobSearchJson.Deserialize<JobPosting>(row.Posting), row.Level is null ? null : new OfferFit(row.Level, row.Reason))).ToList();
        var offers = JobSearchResults.Order(results).Select(result => ToOffer(result, opened.Contains(result.Id))).ToList();
        var query = JobSearchJson.Deserialize<JobSearchQuery>(search.Query);
        // Partie directement chez le fournisseur, le statut dit tout ; prise dans notre base, elle est prête même pendant qu'on complète.
        var isDirect = search.ElsewherePurpose == JobSearchPurposes.Elsewhere;
        var status = isDirect ? JobSearchStatus.Of(search.Outcome) : JobSearchStatus.Ready;
        var asked = JobSearchRules.PriceOf(query.Offers);
        var price = status == JobSearchStatus.Searching ? asked : JobSearchRules.PriceOf(offers.Count);
        // Seules les annonces de notre base ont leur fiche.
        var elsewhere = isDirect
            ? new SearchElsewhere("none", false, null, 0, 0, 0, 0, 0)
            : ElsewhereOf(search, offers.Count, rows.Count(row => !row.IsOurs));
        return new JobSearchReadModel(
            searchId, query.Job, query.Town, query.CountryCode, query.IsRemote, query.From, query.To, query.TailoredCvId, status,
            isDirect ? search.ErrorCode : null, search.RequestedAt, query.Offers, price,
            isDirect ? asked - price : elsewhere.RefundedCredits, offers, RankingOf(search, rows), elsewhere);
    }

    // Ouverte ou non, le handler le dit. Rien trouvé : « done », les crédits rendus ; le fournisseur en panne : « failed ».
    private static SearchElsewhere ElsewhereOf(SearchRow search, int offers, int found)
    {
        if (search.ElsewherePurpose is null)
        {
            var missing = JobSearchRules.ElsewhereFor(offers);
            return new SearchElsewhere("none", false, null, missing.Offers, missing.Credits, 0, 0, 0);
        }

        if (search.Outcome is null)
        {
            return new SearchElsewhere("running", false, null, 0, 0, 0, 0, 0);
        }

        var isFailed = search.Outcome == AiJobCompletedStepRecordConfiguration.Failed && search.ErrorCode != NoJobFound.ErrorCode;
        var given = offers - found;
        var credits = JobSearchRules.PriceOf(offers) - JobSearchRules.PriceOf(given);
        return new SearchElsewhere(
            isFailed ? "failed" : "done", false, null, 0, 0, found, credits, JobSearchRules.ElsewhereFor(given).Credits - credits);
    }

    // Sans tâche de tri, une recherche chez le fournisseur a été triée en même temps que trouvée.
    private static string RankingOf(SearchRow search, List<OfferRow> offers) => search switch
    {
        { HasRanking: false } => offers.Exists(offer => offer.Level is not null) ? "done" : "none",
        { RankingOutcome: null } => "running",
        { RankingOutcome: AiJobCompletedStepRecordConfiguration.Failed } => "failed",
        _ => "done",
    };

    private static FoundOfferReadModel ToOffer(JobSearchResult result, bool isOpened)
    {
        var posting = result.Posting;
        return new FoundOfferReadModel(
            result.Id, posting.Title, posting.Company, posting.Location, posting.IsRemote,
            posting.IsShort ? posting.Text : posting.Text[..JobPosting.ShortText].TrimEnd() + "…",
            posting.IsShort, posting.IsShort && posting.Url.Length > 0 ? posting.Url : null, posting.PostedOn, result.Fit?.Level,
            result.Fit?.Reason ?? "", isOpened, posting.IsResidentsOnly);
    }

    private sealed class SearchRow
    {
        public string Query { get; set; } = "";
        public DateTimeOffset RequestedAt { get; set; }
        public string? ElsewherePurpose { get; set; }
        public string? Outcome { get; set; }
        public string? ErrorCode { get; set; }
        public bool HasRanking { get; set; }
        public string? RankingOutcome { get; set; }
    }

    private sealed class OfferRow
    {
        public Guid Id { get; set; }
        public int Position { get; set; }
        public string Posting { get; set; } = "";
        public bool IsOurs { get; set; }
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
            SELECT s.id AS id, t.job_id IS NOT NULL AS is_elsewhere, s.query->>'job' AS job, s.query->>'town' AS town,
                   s.query->>'countryCode' AS country_code, coalesce((s.query->>'isRemote')::boolean, false) AS is_remote, s.requested_at AS requested_at,
                   c.outcome AS outcome, c.error_code AS error_code,
                   (SELECT count(*)::int FROM job_search_results r WHERE r.search_id = s.id AND r.user_id = {userId}) AS offer_count
            FROM job_searches s
            LEFT JOIN job_search_tasks t ON t.search_id = s.id AND t.user_id = {userId} AND t.purpose = {JobSearchPurposes.Elsewhere}
            LEFT JOIN ai_job_completed_steps c ON c.job_id = t.job_id AND c.user_id = {userId}
            WHERE s.user_id = {userId}
            ORDER BY s.requested_at DESC
            LIMIT {limit}
            """).ToListAsync(cancellationToken);
        return rows.Select(row => new JobSearchSummary(
            row.Id, row.Job, row.Town, row.CountryCode, row.IsRemote, row.IsElsewhere ? JobSearchStatus.Of(row.Outcome) : JobSearchStatus.Ready, row.ErrorCode, row.OfferCount, row.RequestedAt)).ToList();
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public bool IsElsewhere { get; set; }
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

    public const string Ready = "ready";

    public static string Of(string? outcome) => outcome switch
    {
        null => Searching,
        AiJobCompletedStepRecordConfiguration.Failed => "failed",
        _ => Ready,
    };
}