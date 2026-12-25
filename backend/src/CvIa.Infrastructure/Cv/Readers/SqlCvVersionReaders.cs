using CvIa.Application.Cv;
using CvIa.Application.Cv.Queries.GetMyCoverLetter;
using CvIa.Application.Cv.Queries.ListMyCvVersions;
using CvIa.Application.Cv.Queries.ListMyTailoredCvUpdates;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Readers;

/// <summary>UC-062 : trois tables (lettre, langue du CV adapté, fin de la dernière tâche), filtrées par le compte du jeton dans chacune.</summary>
internal sealed class SqlMyCoverLetterReader(CvIaDbContext db) : IMyCoverLetterReader
{
    public async Task<CoverLetterRow?> Find(Guid userId, Guid tailoredCvId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT l.tailored_cv_id AS tailored_cv_id, l.tone AS tone, COALESCE(c.language, 'fr') AS language, l.body AS body,
                   s.outcome AS outcome, s.error_code AS error_code, l.version AS version, l.updated_at AS updated_at
            FROM cover_letters l
            LEFT JOIN tailored_cv_contents c ON c.tailored_cv_id = l.tailored_cv_id AND c.user_id = {userId}
            LEFT JOIN ai_job_completed_steps s ON s.job_id = l.job_id AND s.user_id = {userId}
            WHERE l.tailored_cv_id = {tailoredCvId} AND l.user_id = {userId}
            """).ToListAsync(cancellationToken);
        return rows.Select(r => new CoverLetterRow(r.TailoredCvId, r.Tone, r.Language, r.Body, r.Outcome, r.ErrorCode, r.Version, r.UpdatedAt))
            .SingleOrDefault();
    }

    private sealed class Row
    {
        public Guid TailoredCvId { get; set; }
        public string Tone { get; set; } = "";
        public string Language { get; set; } = "";
        public string? Body { get; set; }
        public string? Outcome { get; set; }
        public string? ErrorCode { get; set; }
        public int Version { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
    }
}

/// <summary>
/// UC-065 : les versions d'un CV adapté ou de sa lettre, les plus récentes en haut (index <c>(user_id, tailored_cv_id, created_at)</c>).
/// Le CV (ou la lettre) est vérifié dans la même requête : absent ou d'un autre compte, aucune ligne et <c>null</c>.
/// </summary>
internal sealed class SqlMyCvVersionsReader(CvIaDbContext db) : IMyCvVersionsReader
{
    public async Task<IReadOnlyList<CvVersionSummary>?> List(Guid userId, Guid tailoredCvId, bool letter, CancellationToken cancellationToken)
    {
        var rows = letter
            ? await db.Database.SqlQuery<Row>($"""
                SELECT v.id AS id, v.reason AS reason, v.tone AS tone, v.created_at AS created_at
                FROM cover_letters l
                LEFT JOIN cover_letter_versions v ON v.tailored_cv_id = l.tailored_cv_id AND v.user_id = {userId}
                WHERE l.tailored_cv_id = {tailoredCvId} AND l.user_id = {userId}
                ORDER BY v.created_at DESC, v.id DESC
                LIMIT 20
                """).ToListAsync(cancellationToken)
            : await db.Database.SqlQuery<Row>($"""
                SELECT v.id AS id, v.reason AS reason, '' AS tone, v.created_at AS created_at
                FROM tailored_cvs t
                LEFT JOIN tailored_cv_versions v ON v.tailored_cv_id = t.id AND v.user_id = {userId}
                WHERE t.id = {tailoredCvId} AND t.user_id = {userId}
                ORDER BY v.created_at DESC, v.id DESC
                LIMIT 20
                """).ToListAsync(cancellationToken);
        return rows.Count == 0
            ? null
            : rows.Where(r => r.Id is not null)
                .Select(r => new CvVersionSummary(r.Id!.Value, r.Reason ?? "", r.Tone ?? "", r.CreatedAt ?? DateTimeOffset.MinValue))
                .ToList();
    }

    private sealed class Row
    {
        public Guid? Id { get; set; }
        public string? Reason { get; set; }
        public string? Tone { get; set; }
        public DateTimeOffset? CreatedAt { get; set; }
    }
}

/// <summary>UC-067 : les CV adaptés prêts et leur document (deux tables), filtrés par le compte du jeton dans chacune.</summary>
internal sealed class SqlMyTailoredCvDocumentsReader(CvIaDbContext db) : IMyTailoredCvDocumentsReader
{
    public async Task<IReadOnlyList<TailoredCvDocumentRow>> List(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT t.id AS id, t.offer_id AS offer_id, t.title AS title, c.score_after AS score_after, t.created_at AS created_at,
                   c.language AS language, c.document::text AS document, o.document::text AS original
            FROM tailored_cvs t
            JOIN tailored_cv_contents c ON c.tailored_cv_id = t.id AND c.user_id = {userId}
            LEFT JOIN tailored_cv_sources o ON o.tailored_cv_id = t.id AND o.user_id = {userId}
            WHERE t.user_id = {userId}
            ORDER BY t.created_at DESC, t.id DESC
            LIMIT 100
            """).ToListAsync(cancellationToken);
        return rows.Select(r => new TailoredCvDocumentRow(
                r.Id, r.OfferId, r.Title, r.ScoreAfter, r.CreatedAt, r.Language, CvDocumentJson.Deserialize(r.Document),
                r.Original is null ? null : CvDocumentJson.Deserialize(r.Original)))
            .ToList();
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public Guid? OfferId { get; set; }
        public string Title { get; set; } = "";
        public int? ScoreAfter { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public string Language { get; set; } = "";
        public string Document { get; set; } = "";
        public string? Original { get; set; }
    }
}