using CvIa.Application.Cv;
using CvIa.Application.Cv.Queries.GetMyTailoredCv;
using CvIa.Application.Cv.Queries.ListMyTailoredCvs;
using CvIa.Application.JobOffers;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Readers;

/// <summary>Sept tables (CV adapté, contenu, CV d'origine, fiche de l'offre, étapes terminées, tâche et sa fin) : SQL pur paramétré, filtré par le compte du jeton dans chacune.</summary>
internal sealed class SqlMyTailoredCvReader(CvIaDbContext db) : IMyTailoredCvReader
{
    public async Task<TailoredCvRow?> Find(Guid userId, Guid tailoredCvId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT t.id AS id, t.offer_id AS offer_id, t.title AS title, t.version AS version, t.created_at AS created_at,
                   c.document::text AS document, c.language AS language, c.score_before AS score_before, c.score_after AS score_after,
                   s.outcome AS outcome, s.error_code AS error_code,
                   o.document::text AS original, o.changes::text AS changes, p.steps AS steps, (j.kind = {AiJobKinds.CvTranslate}) AS is_translation,
                   h.sheet::text AS sheet
            FROM tailored_cvs t
            LEFT JOIN tailored_cv_contents c ON c.tailored_cv_id = t.id AND c.user_id = {userId}
            LEFT JOIN job_offer_sheets h ON h.offer_id = t.offer_id AND h.user_id = {userId}
            LEFT JOIN tailored_cv_sources o ON o.tailored_cv_id = t.id AND o.user_id = {userId}
            LEFT JOIN LATERAL (
                SELECT string_agg(w.step, ',' ORDER BY array_position(ARRAY['profile','experiences','skills'], w.step)) AS steps
                FROM tailored_cv_completed_steps w
                WHERE w.tailored_cv_id = t.id AND w.user_id = {userId}) p ON c.tailored_cv_id IS NULL
            LEFT JOIN ai_jobs j ON j.id = t.job_id AND j.user_id = {userId}
            LEFT JOIN ai_job_completed_steps s ON s.job_id = t.job_id AND s.user_id = {userId}
            WHERE t.id = {tailoredCvId} AND t.user_id = {userId}
            """).ToListAsync(cancellationToken);
        return rows.Select(row => new TailoredCvRow(
            row.Id,
            row.OfferId,
            row.Title,
            row.Document is null
                ? null
                : new TailoredCvContent(CvDocumentJson.Deserialize(row.Document), row.Language ?? "fr", row.ScoreBefore, row.ScoreAfter)
                {
                    Source = row.Original is null || row.Changes is null
                        ? null
                        : new TailoredCvSource(CvDocumentJson.Deserialize(row.Original), TailoringJson.Changes(row.Changes)),
                },
            row.Outcome,
            row.ErrorCode,
            row.Version,
            row.CreatedAt,
            new TailoringProgress(row.Steps?.Split(',') ?? []),
            row.IsTranslation == true)
        {
            Offer = row.Sheet is null ? null : JobOfferSheetJson.Deserialize(row.Sheet),
        }).SingleOrDefault();
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public Guid? OfferId { get; set; }
        public string Title { get; set; } = "";
        public int Version { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public string? Document { get; set; }
        public string? Language { get; set; }
        public int? ScoreBefore { get; set; }
        public int? ScoreAfter { get; set; }
        public string? Outcome { get; set; }
        public string? ErrorCode { get; set; }
        public string? Original { get; set; }
        public string? Changes { get; set; }
        public string? Steps { get; set; }
        public bool? IsTranslation { get; set; }
        public string? Sheet { get; set; }
    }
}

/// <summary>UC-061 R1 : quatre tables, les plus récents en haut (index <c>(user_id, created_at)</c>), 100 au plus.</summary>
internal sealed class SqlMyTailoredCvsReader(CvIaDbContext db) : IMyTailoredCvsReader
{
    public async Task<IReadOnlyList<TailoredCvSummary>> List(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT t.id AS id, t.offer_id AS offer_id, t.title AS title, t.created_at AS created_at,
                   c.score_after AS score_after, c.language AS language, (c.tailored_cv_id IS NOT NULL) AS is_ready, s.outcome AS outcome,
                   (j.kind = {AiJobKinds.CvTranslate}) AS is_translation
            FROM tailored_cvs t
            LEFT JOIN tailored_cv_contents c ON c.tailored_cv_id = t.id AND c.user_id = {userId}
            LEFT JOIN ai_jobs j ON j.id = t.job_id AND j.user_id = {userId}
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
            row.CreatedAt,
            row.Language,
            row.IsTranslation == true)).ToList();
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public Guid? OfferId { get; set; }
        public string Title { get; set; } = "";
        public DateTimeOffset CreatedAt { get; set; }
        public int? ScoreAfter { get; set; }
        public bool IsReady { get; set; }
        public string? Language { get; set; }
        public bool? IsTranslation { get; set; }
        public string? Outcome { get; set; }
    }
}