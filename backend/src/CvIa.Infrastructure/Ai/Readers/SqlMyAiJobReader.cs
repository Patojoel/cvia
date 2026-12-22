using CvIa.Application.Ai.Queries.GetMyAiJob;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Ai.Readers;

/// <summary>Deux tables : SQL pur paramétré, filtré par le compte du jeton dans chacune.</summary>
internal sealed class SqlMyAiJobReader(CvIaDbContext db) : IMyAiJobReader
{
    public async Task<MyAiJobRow?> Find(Guid userId, Guid jobId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT j.id AS id, j.kind AS kind, s.outcome AS outcome, s.error_code AS error_code
            FROM ai_jobs j
            LEFT JOIN ai_job_completed_steps s ON s.job_id = j.id AND s.user_id = {userId}
            WHERE j.id = {jobId} AND j.user_id = {userId}
            """).ToListAsync(cancellationToken);
        return rows.Select(row => new MyAiJobRow(row.Id, row.Kind, row.Outcome, row.ErrorCode)).SingleOrDefault();
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public string Kind { get; set; } = "";
        public string? Outcome { get; set; }
        public string? ErrorCode { get; set; }
    }
}