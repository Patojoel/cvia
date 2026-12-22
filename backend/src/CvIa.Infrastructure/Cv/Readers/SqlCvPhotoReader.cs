using CvIa.Application.Cv.Queries.GetMyCvPhoto;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Readers;

/// <summary>Deux tables (la photo et sa retouche) : SQL pur paramétré, filtré par le compte du jeton dans chacune.</summary>
internal sealed class SqlCvPhotoReader(CvIaDbContext db) : ICvPhotoReader
{
    public async Task<CvPhotoReadModel?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<StateRow>($"""
            SELECT p.uploaded_at AS uploaded_at, (r.user_id IS NOT NULL) AS has_retouch, COALESCE(r.in_use, false) AS uses_retouched
            FROM cv_photos p
            LEFT JOIN cv_photo_retouches r ON r.user_id = p.user_id AND r.user_id = {userId}
            WHERE p.user_id = {userId}
            """).ToListAsync(cancellationToken);
        return rows.Select(row => new CvPhotoReadModel(row.UploadedAt, row.HasRetouch, row.UsesRetouched)).SingleOrDefault();
    }

    public async Task<CvPhotoImage?> Image(Guid userId, CvPhotoVariant variant, CancellationToken cancellationToken)
    {
        var name = variant.ToString().ToLowerInvariant();
        var rows = await db.Database.SqlQuery<ImageRow>($"""
            SELECT CASE WHEN {name} = 'retouched' OR ({name} = 'current' AND r.in_use) THEN r.content ELSE p.content END AS content,
                   CASE WHEN {name} = 'retouched' OR ({name} = 'current' AND r.in_use) THEN r.content_type ELSE p.content_type END AS content_type
            FROM cv_photos p
            LEFT JOIN cv_photo_retouches r ON r.user_id = p.user_id AND r.user_id = {userId}
            WHERE p.user_id = {userId}
            """).ToListAsync(cancellationToken);
        var row = rows.SingleOrDefault();
        return row?.Content is null || row.ContentType is null ? null : new CvPhotoImage(row.Content, row.ContentType);
    }

    private sealed class StateRow
    {
        public DateTimeOffset UploadedAt { get; set; }
        public bool HasRetouch { get; set; }
        public bool UsesRetouched { get; set; }
    }

    private sealed class ImageRow
    {
        public byte[]? Content { get; set; }
        public string? ContentType { get; set; }
    }
}