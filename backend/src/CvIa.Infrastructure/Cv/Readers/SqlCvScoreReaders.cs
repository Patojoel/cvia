using CvIa.Application.Cv;
using CvIa.Application.Cv.Queries;
using CvIa.Application.Cv.Queries.GetMyGlobalCvScore;
using CvIa.Application.Cv.Queries.GetMyTailoredCvScore;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Readers;

/// <summary>UC-094 : deux tables (score, fin de sa tâche), SQL paramétré filtré par le compte du jeton dans chacune.</summary>
internal sealed class SqlMyTailoredCvScoreReader(CvIaDbContext db) : IMyTailoredCvScoreReader
{
    public async Task<CvAssessmentRow<TailoredCvScore>?> Find(Guid userId, Guid tailoredCvId, CancellationToken cancellationToken) =>
        CvScoreRow.ToAssessment<TailoredCvScore>(await db.Database.SqlQuery<CvScoreRow>($"""
            SELECT a.source_hash AS source_hash, (a.job_id IS NOT NULL) AS has_job, a.result::text AS result, s.outcome AS outcome
            FROM tailored_cv_scores a
            LEFT JOIN ai_job_completed_steps s ON s.job_id = a.job_id AND s.user_id = {userId}
            WHERE a.tailored_cv_id = {tailoredCvId} AND a.user_id = {userId}
            """).ToListAsync(cancellationToken));
}

/// <summary>UC-095 : deux tables (score, fin de sa tâche), SQL paramétré filtré par le compte du jeton dans chacune.</summary>
internal sealed class SqlMyGlobalCvScoreReader(CvIaDbContext db) : IMyGlobalCvScoreReader
{
    public async Task<CvAssessmentRow<CvQuality>?> Find(Guid userId, Guid globalCvId, CancellationToken cancellationToken) =>
        CvScoreRow.ToAssessment<CvQuality>(await db.Database.SqlQuery<CvScoreRow>($"""
            SELECT a.source_hash AS source_hash, (a.job_id IS NOT NULL) AS has_job, a.result::text AS result, s.outcome AS outcome
            FROM global_cv_scores a
            LEFT JOIN ai_job_completed_steps s ON s.job_id = a.job_id AND s.user_id = {userId}
            WHERE a.global_cv_id = {globalCvId} AND a.user_id = {userId}
            """).ToListAsync(cancellationToken));
}

internal sealed class CvScoreRow
{
    public string SourceHash { get; set; } = "";
    public bool HasJob { get; set; }
    public string? Result { get; set; }
    public string? Outcome { get; set; }

    public static CvAssessmentRow<T>? ToAssessment<T>(List<CvScoreRow> rows)
        where T : class =>
        rows.Select(row => new CvAssessmentRow<T>(
            row.SourceHash, row.HasJob, row.Result is null ? null : TailoringJson.Score<Assessed<T>>(row.Result), row.Outcome)).SingleOrDefault();
}