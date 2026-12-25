using CvIa.Application.Admin.Queries.ListPrompts;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Admin.Readers;

/// <summary>Lecture d'administration, tous comptes : aucun filtre user_id, seuls des nombres sortent.</summary>
internal sealed class SqlPromptsReader(CvIaDbContext db) : IPromptsReader
{
    public async Task<IReadOnlyList<ChosenPrompt>> Chosen(CancellationToken cancellationToken) =>
        await db.ActivePromptVersions.AsNoTracking()
            .Select(p => new ChosenPrompt(p.Prompt, p.ActiveVersion, p.Version))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PromptVersionRow>> Usage(DateTimeOffset since, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT r.prompt_version AS name,
                   count(*)::int AS calls,
                   count(DISTINCT coalesce(c.job_id, c.id))::int AS actions,
                   (count(DISTINCT coalesce(c.job_id, c.id)) FILTER (WHERE r.cost_usd_micros IS NOT NULL))::int AS actions_with_known_cost,
                   coalesce(sum(r.cost_usd_micros), 0)::bigint AS known_cost_usd_micros,
                   (count(*) FILTER (WHERE r.outcome <> 'succeeded'))::int AS failed_calls
            FROM ai_calls c
            JOIN ai_call_results r ON r.call_id = c.id
            WHERE c.called_at >= {since}
            GROUP BY r.prompt_version
            """).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new PromptVersionRow(
            row.Name, row.Calls, row.Actions, row.ActionsWithKnownCost, row.KnownCostUsdMicros, row.FailedCalls))];
    }

    private sealed class Row
    {
        public string Name { get; set; } = "";
        public int Calls { get; set; }
        public int Actions { get; set; }
        public int ActionsWithKnownCost { get; set; }
        public long KnownCostUsdMicros { get; set; }
        public int FailedCalls { get; set; }
    }
}