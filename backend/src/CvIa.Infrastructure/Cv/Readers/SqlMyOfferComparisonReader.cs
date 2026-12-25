using System.Text.Json;

using CvIa.Application.Cv;
using CvIa.Application.Cv.Queries.GetMyOfferComparison;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Readers;

/// <summary>UC-068 : trois tables (comparaison, réponses, fin de la tâche), SQL paramétré filtré par le compte du jeton dans chacune.</summary>
internal sealed class SqlMyOfferComparisonReader(CvIaDbContext db) : IMyOfferComparisonReader
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<OfferComparisonRow?> Find(Guid userId, Guid offerId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT c.source_hash AS source_hash, c.score::text AS score, s.outcome AS outcome,
                   (SELECT json_agg(json_build_object(
                               'demand', a.demand, 'level', a.level, 'place', a.place, 'statement', a.statement, 'answeredAt', a.answered_at)
                           ORDER BY a.answered_at, a.demand)::text
                    FROM offer_answers a
                    WHERE a.offer_id = c.offer_id AND a.user_id = {userId}) AS answers
            FROM offer_comparisons c
            LEFT JOIN ai_job_completed_steps s ON s.job_id = c.job_id AND s.user_id = {userId}
            WHERE c.offer_id = {offerId} AND c.user_id = {userId}
            """).ToListAsync(cancellationToken);
        return rows.Select(row => new OfferComparisonRow(
            row.SourceHash,
            row.Score is null ? null : TailoringJson.Score<OfferScore>(row.Score),
            row.Answers is null ? [] : JsonSerializer.Deserialize<List<OfferAnswer>>(row.Answers, Json) ?? [],
            row.Outcome)).SingleOrDefault();
    }

    private sealed class Row
    {
        public string SourceHash { get; set; } = "";
        public string? Score { get; set; }
        public string? Outcome { get; set; }
        public string? Answers { get; set; }
    }
}