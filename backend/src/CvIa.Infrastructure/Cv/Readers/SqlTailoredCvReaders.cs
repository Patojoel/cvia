using CvIa.Application.Cv;
using CvIa.Application.Cv.Queries.GetMyTailoredCv;
using CvIa.Application.Cv.Queries.ListMyTailoredCvs;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Readers;

/// <summary>Trois tables (CV adapté, contenu, fin de la tâche) : SQL pur paramétré, filtré par le compte du jeton dans chacune.</summary>
internal sealed class SqlMyTailoredCvReader(CvIaDbContext db) : IMyTailoredCvReader
{
    public async Task<TailoredCvRow?> Find(Guid userId, Guid tailoredCvId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT t.id AS id, t.offer_id AS offer_id, t.title AS title, t.version AS version, t.created_at AS created_at,
                   c.document::text AS document, c.language AS language, c.score_before AS score_before, c.score_after AS score_after,
                   s.outcome AS outcome, s.error_code AS error_code
            FROM tailored_cvs t
            LEFT JOIN tailored_cv_contents c ON c.tailored_cv_id = t.id AND c.user_id = {userId}
            LEFT JOIN ai_job_completed_steps s ON s.job_id = t.job_id AND s.user_id = {userId}
            WHERE t.id = {tailoredCvId} AND t.user_id = {userId}
            """).ToListAsync(cancellationToken);
        return rows.Select(row => new TailoredCvRow(
            row.Id,
            row.OfferId,
            row.Title,
            row.Document is null
                ? null
                : new TailoredCvContent(CvDocumentJson.Deserialize(row.Document), row.Language ?? "fr", row.ScoreBefore ?? 0, row.ScoreAfter ?? 0),
            row.Outcome,
            row.ErrorCode,
            row.Version,
            row.CreatedAt)).SingleOrDefault();
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public Guid OfferId { get; set; }
        public string Title { get; set; } = "";
        public int Version { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public string? Document { get; set; }
        public string? Language { get; set; }
        public int? ScoreBefore { get; set; }
        public int? ScoreAfter { get; set; }
        public string? Outcome { get; set; }
        public string? ErrorCode { get; set; }
    }
}

/// <summary>UC-061 R1 : trois tables, les plus récents en haut (index <c>(user_id, created_at)</c>), 100 au plus.</summary>
internal sealed class SqlMyTailoredCvsReader(CvIaDbContext db) : IMyTailoredCvsReader
{
    public async Task<IReadOnlyList<TailoredCvSummary>> List(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT t.id AS id, t.offer_id AS offer_id, t.title AS title, t.created_at AS created_at,
                   c.score_after AS score_after, (c.tailored_cv_id IS NOT NULL) AS is_ready, s.outcome AS outcome
            FROM tailored_cvs t
            LEFT JOIN tailored_cv_contents c ON c.tailored_cv_id = t.id AND c.user_id = {userId}
            LEFT JOIN ai_job_completed_steps s ON s.job_id = t.job_id AND s.user_id = {userId}
            WHERE t.user_id = {userId}
            ORDER BY t.created_at DESC, t.id DESC
            LIMIT 100
            """).ToListAsync(cancellationToken);
        return rows.Select(row => new TailoredCvSummary(
            row.Id,
            row.OfferId,
            row.Title,
            row.IsReady ? "ready" : row.Outcome == GetMyTailoredCvHandler.Failed ? "failed" : "generating",
            row.ScoreAfter,
            row.CreatedAt)).ToList();
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public Guid OfferId { get; set; }
        public string Title { get; set; } = "";
        public DateTimeOffset CreatedAt { get; set; }
        public int? ScoreAfter { get; set; }
        public bool IsReady { get; set; }
        public string? Outcome { get; set; }
    }
}