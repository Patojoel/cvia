using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>UC-065 R2 : avant d'ajouter une version, n'en garder que les 19 plus récentes (20 avec la nouvelle).</summary>
internal static class CvVersions
{
    public static Task KeepRecent(CvIaDbContext db, string table, Guid userId, Guid tailoredCvId, CancellationToken cancellationToken)
    {
        const int Keep = TailoredCvVersionReasons.Kept - 1;
        return table switch
        {
            "tailored_cv_versions" => db.Database.ExecuteSqlAsync($"""
                DELETE FROM tailored_cv_versions
                WHERE user_id = {userId} AND tailored_cv_id = {tailoredCvId} AND id NOT IN (
                    SELECT id FROM tailored_cv_versions
                    WHERE user_id = {userId} AND tailored_cv_id = {tailoredCvId}
                    ORDER BY created_at DESC, id DESC
                    LIMIT {Keep})
                """, cancellationToken),
            "cover_letter_versions" => db.Database.ExecuteSqlAsync($"""
                DELETE FROM cover_letter_versions
                WHERE user_id = {userId} AND tailored_cv_id = {tailoredCvId} AND id NOT IN (
                    SELECT id FROM cover_letter_versions
                    WHERE user_id = {userId} AND tailored_cv_id = {tailoredCvId}
                    ORDER BY created_at DESC, id DESC
                    LIMIT {Keep})
                """, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(table)),
        };
    }
}