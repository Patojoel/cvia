using CvIa.Application.Admin.Queries.GetAiCosts;
using CvIa.Domain.Admin;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Admin.Readers;

/// <summary>Lecture d'administration, tous comptes : aucun filtre user_id, aucun compte n'en sort.</summary>
internal sealed class SqlAiCostsReader(CvIaDbContext db) : IAiCostsReader
{
    public async Task<(IReadOnlyList<AiCostRow> Rows, AiCostRow Totals)> Calls(
        DateTimeOffset from, DateTimeOffset to, string groupBy, CancellationToken cancellationToken)
    {
        // Le regroupement est un paramètre comparé, jamais un nom de colonne écrit dans le SQL. La clé n'est jamais NULL :
        // seule la ligne de total l'est.
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT g.key,
                   count(*)::int AS calls,
                   count(DISTINCT g.action_id)::int AS actions,
                   (count(DISTINCT g.action_id) FILTER (WHERE g.cost IS NOT NULL))::int AS actions_with_known_cost,
                   coalesce(sum(g.cost), 0)::bigint AS known_cost_usd_micros,
                   (count(*) FILTER (WHERE g.cost IS NULL))::int AS unknown_cost_calls,
                   (count(*) FILTER (WHERE g.outcome <> 'succeeded'))::int AS failed_calls
            FROM (
                SELECT CASE {groupBy}
                           WHEN 'action' THEN c.action
                           WHEN 'model' THEN r.model
                           WHEN 'prompt_version' THEN r.prompt_version
                           WHEN 'country' THEN coalesce(c.country_code::text, 'unknown')
                           ELSE coalesce(c.ui_language, 'unknown')
                       END AS key,
                       coalesce(c.job_id, c.id) AS action_id, r.cost_usd_micros AS cost, r.outcome
                FROM ai_calls c
                JOIN ai_call_results r ON r.call_id = c.id
                WHERE c.called_at >= {from} AND c.called_at < {to}
            ) g
            GROUP BY GROUPING SETS ((g.key), ())
            ORDER BY known_cost_usd_micros DESC, g.key
            """).ToListAsync(cancellationToken);
        var all = rows.Select(row => new AiCostRow(
            row.Key, row.Calls, row.Actions, row.ActionsWithKnownCost, row.KnownCostUsdMicros, row.UnknownCostCalls, row.FailedCalls)).ToList();
        return (all.Where(row => row.Key is not null).ToList(), all.Single(row => row.Key is null));
    }

    public async Task<IReadOnlyList<Revenue>> ConfirmedRevenue(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<RevenueSum>($"""
            SELECT p.currency::text AS currency, sum(p.amount_minor)::bigint AS amount_minor, max(x.minor_per_usd) AS minor_per_usd
            FROM payment_completed_steps s
            JOIN payments p ON p.id = s.payment_id
            LEFT JOIN usd_exchange_rates x ON x.currency = p.currency
            WHERE s.outcome = 'confirmed' AND s.completed_at >= {from} AND s.completed_at < {to}
            GROUP BY p.currency
            ORDER BY p.currency
            """).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new Revenue(row.Currency, row.AmountMinor, row.MinorPerUsd))];
    }

    private sealed class Row
    {
        public string? Key { get; set; }
        public int Calls { get; set; }
        public int Actions { get; set; }
        public int ActionsWithKnownCost { get; set; }
        public long KnownCostUsdMicros { get; set; }
        public int UnknownCostCalls { get; set; }
        public int FailedCalls { get; set; }
    }

    private sealed class RevenueSum
    {
        public string Currency { get; set; } = "";
        public long AmountMinor { get; set; }
        public long? MinorPerUsd { get; set; }
    }
}