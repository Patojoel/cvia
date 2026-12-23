using CvIa.Application.JobOffers;
using CvIa.Application.JobOffers.Queries.GetMyJobOffer;
using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobOffers.Readers;

/// <summary>Trois tables (offre, fiche, fin de la tâche) : SQL pur paramétré, filtré par le compte du jeton dans chacune.</summary>
internal sealed class SqlMyJobOfferReader(CvIaDbContext db) : IMyJobOfferReader
{
    public async Task<JobOfferReadModel?> Find(Guid userId, Guid offerId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT o.id AS id, o.source AS source, o.version AS version, o.created_at AS created_at,
                   s.sheet::text AS sheet, c.outcome AS outcome, c.error_code AS error_code
            FROM job_offers o
            LEFT JOIN job_offer_sheets s ON s.offer_id = o.id AND s.user_id = {userId}
            LEFT JOIN ai_job_completed_steps c ON c.job_id = o.job_id AND c.user_id = {userId}
            WHERE o.id = {offerId} AND o.user_id = {userId}
            """).ToListAsync(cancellationToken);
        return rows.Select(ToReadModel).SingleOrDefault();
    }

    private static JobOfferReadModel ToReadModel(Row row)
    {
        var status = row.Sheet is not null ? "ready" : row.Outcome == AiJobCompletedStepRecordConfiguration.Failed ? "failed" : "reading";
        return new JobOfferReadModel(
            row.Id,
            row.Source,
            status,
            status == "failed" ? row.ErrorCode : null,
            row.Sheet is null ? null : JobOfferSheetJson.Deserialize(row.Sheet),
            row.Version,
            row.CreatedAt);
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public string Source { get; set; } = "";
        public int Version { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public string? Sheet { get; set; }
        public string? Outcome { get; set; }
        public string? ErrorCode { get; set; }
    }
}