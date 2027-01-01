using CvIa.Application.JobCatalog.Queries.GetJobSearchMonth;
using CvIa.Domain.Ai;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Readers;

/// <summary>Lecture d'administration, tous comptes : aucun filtre <c>user_id</c>, aucun nom ni contact.</summary>
internal sealed class SqlGetJobSearchMonthReader(CvIaDbContext db) : IGetJobSearchMonthReader
{
    public async Task<MonthSearchesReadModel> Searches(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        // Vide : partie directement chez le fournisseur, finie, et sans une seule offre.
        var row = await db.Database.SqlQuery<SearchesRow>($"""
            WITH marks AS (
                SELECT s.id,
                       COALESCE(bool_or(t.purpose = {JobSearchPurposes.Elsewhere}), FALSE) AS is_elsewhere,
                       COALESCE(bool_or(t.purpose = {JobSearchPurposes.Complete}), FALSE) AS is_completed,
                       COALESCE(bool_or(t.purpose = {JobSearchPurposes.Elsewhere} AND c.job_id IS NOT NULL), FALSE) AS is_over
                FROM job_searches s
                LEFT JOIN job_search_tasks t ON t.user_id = s.user_id AND t.search_id = s.id
                LEFT JOIN ai_job_completed_steps c ON c.job_id = t.job_id
                WHERE s.requested_at >= {from} AND s.requested_at < {to}
                GROUP BY s.id),
            -- Figé : sinon le test sur les offres serait refait pour chacun des quatre comptes.
            kinds AS MATERIALIZED (
                SELECT CASE
                           WHEN m.is_over AND NOT EXISTS (SELECT 1 FROM job_search_results r WHERE r.search_id = m.id) THEN 'empty'
                           WHEN m.is_elsewhere THEN 'elsewhere'
                           WHEN m.is_completed THEN 'completed'
                           ELSE 'ours'
                       END AS kind
                FROM marks m)
            SELECT count(*)::int AS total,
                   (count(*) FILTER (WHERE kind = 'ours'))::int AS ours,
                   (count(*) FILTER (WHERE kind = 'completed'))::int AS completed,
                   (count(*) FILTER (WHERE kind = 'elsewhere'))::int AS elsewhere,
                   (count(*) FILTER (WHERE kind = 'empty'))::int AS empty
            FROM kinds
            """).SingleAsync(cancellationToken);
        return new MonthSearchesReadModel(row.Total, row.Ours, row.Completed, row.Elsewhere, row.Empty);
    }

    // Un essai est la tâche d'un administrateur ; un tri d'alerte est le seul tri sans tâche.
    public async Task<IReadOnlyList<MonthAiUsageReadModel>> Ai(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<AiRow>($"""
            SELECT CASE
                       WHEN j.id IS NOT NULL THEN 'trial'
                       WHEN c.action = {AiActions.PostingRead} THEN 'reading'
                       WHEN c.action = {AiActions.TradeClassify} THEN 'classify'
                       WHEN c.job_id IS NOT NULL THEN 'search_ranking'
                       ELSE 'alert_ranking'
                   END AS usage,
                   count(*)::int AS calls,
                   sum(r.cost_usd_micros)::bigint AS cost,
                   (count(*) FILTER (WHERE r.cost_usd_micros IS NULL))::int AS unknown
            FROM ai_calls c
            LEFT JOIN ai_call_results r ON r.call_id = c.id
            LEFT JOIN ai_jobs j ON j.id = c.job_id AND j.kind = {AiJobKinds.SourceTrial}
            WHERE c.called_at >= {from} AND c.called_at < {to}
              AND c.action IN ({AiActions.PostingRead}, {AiActions.TradeClassify}, {AiActions.RankOffers})
            GROUP BY 1
            """).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new MonthAiUsageReadModel(row.Usage, row.Calls, row.Cost, row.Unknown))];
    }

    // Une recherche se paie par sa tâche chez le fournisseur, ou sans tâche dans notre base. Les offerts partent en premier : ce qui
    // est rendu par la tâche réduit d'abord les achetés ; ce qu'un administrateur rend aussi.
    public async Task<MonthCreditsReadModel> Credits(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var row = await db.Database.SqlQuery<CreditsRow>($"""
            WITH paid AS (
                SELECT r.offered_credits, r.credits - COALESCE(back.amount, 0) AS price, COALESCE(fix.amount, 0) AS returned
                FROM credit_reservation_completed_steps f
                JOIN credit_reservations r ON r.id = f.reservation_id
                LEFT JOIN ai_jobs j ON j.id = r.source_id
                LEFT JOIN credit_entries back ON back.kind = 'refund' AND back.source_id = r.id
                LEFT JOIN credit_entries fix ON fix.kind = 'adjustment' AND fix.source_id = r.source_id AND fix.amount > 0
                WHERE f.outcome = 'debited' AND f.completed_at >= {from} AND f.completed_at < {to}
                  AND (j.id IS NULL OR j.kind = {AiJobKinds.OffersSearch})),
            split AS (
                SELECT LEAST(offered_credits, price) AS offered, price - LEAST(offered_credits, price) AS purchased, returned
                FROM paid)
            SELECT COALESCE(sum(GREATEST(purchased - returned, 0)), 0)::int AS purchased,
                   COALESCE(sum(GREATEST(offered - GREATEST(returned - purchased, 0), 0)), 0)::int AS offered
            FROM split
            """).SingleAsync(cancellationToken);
        return new MonthCreditsReadModel(row.Purchased, row.Offered);
    }

    public async Task<IReadOnlyList<SearchWithoutResult>> WithoutResult(
        DateOnly month, DateTimeOffset from, DateTimeOffset to, string timeZone, CancellationToken cancellationToken)
    {
        var next = month.AddMonths(1);
        var rows = await db.Database.SqlQuery<EmptyRow>($"""
            SELECT e.user_id, e.country_code, e.job, e.town, e.searched_on AS day
            FROM empty_searches e
            WHERE e.searched_on >= {month} AND e.searched_on < {next}
            UNION ALL
            SELECT s.user_id, s.query->>'countryCode', s.query->>'job', s.query->>'town', (t.requested_at AT TIME ZONE {timeZone})::date
            FROM job_search_tasks t
            JOIN ai_job_completed_steps c ON c.job_id = t.job_id AND c.error_code = {NoJobFound.ErrorCode}
            JOIN job_searches s ON s.id = t.search_id AND s.user_id = t.user_id
            WHERE t.purpose IN ({JobSearchPurposes.Elsewhere}, {JobSearchPurposes.Complete})
              AND t.requested_at >= {from} AND t.requested_at < {to}
            """).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new SearchWithoutResult(row.UserId, row.CountryCode, row.Job, row.Town, row.Day))];
    }

    private sealed record SearchesRow(int Total, int Ours, int Completed, int Elsewhere, int Empty);

    private sealed record AiRow(string Usage, int Calls, long? Cost, int Unknown);

    private sealed record CreditsRow(int Purchased, int Offered);

    private sealed record EmptyRow(Guid UserId, string CountryCode, string Job, string Town, DateOnly Day);
}