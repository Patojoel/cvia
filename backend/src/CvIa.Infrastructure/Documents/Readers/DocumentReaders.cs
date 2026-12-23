using CvIa.Application.Cv;
using CvIa.Application.Documents.Queries.GetMyCvDocument;
using CvIa.Application.Documents.Queries.GetMyCvLayout;
using CvIa.Application.Documents.Queries.GetMyCvStyle;
using CvIa.Domain.Cv;
using CvIa.Domain.Documents;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Documents.Readers;

/// <summary>Deux tables de référence (pays et modèles) : SQL pur paramétré ; aucune donnée d'un compte.</summary>
internal sealed class SqlDocumentCountryReader(CvIaDbContext db) : IDocumentCountryReader
{
    public async Task<DocumentCountrySettings?> Find(string countryCode, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT c.default_format AS default_format, t.template AS template
            FROM document_countries c
            JOIN document_country_templates t ON t.country_code = c.country_code
            WHERE c.country_code = {countryCode}
            ORDER BY t.position
            """).ToListAsync(cancellationToken);
        return rows.Count == 0 ? null : new DocumentCountrySettings(rows[0].DefaultFormat, [.. rows.Select(r => r.Template)]);
    }

    private sealed class Row
    {
        public string DefaultFormat { get; set; } = "";
        public string Template { get; set; } = "";
    }
}

/// <summary>Une table, filtrée par le compte du jeton.</summary>
internal sealed class EfCvLayoutReader(CvIaDbContext db) : ICvLayoutReader
{
    public Task<CvLayoutRow?> Find(Guid userId, CancellationToken cancellationToken) =>
        db.CvLayouts.AsNoTracking()
            .Where(l => l.UserId == userId)
            .Select(l => new CvLayoutRow(l.Template, l.Format, l.ShowPhoto))
            .SingleOrDefaultAsync(cancellationToken);
}

/// <summary>Trois tables (CV global, photo, retouche) : SQL pur paramétré, filtré par le compte du jeton dans chacune.</summary>
internal sealed class SqlCvDocumentSourceReader(CvIaDbContext db) : ICvDocumentSourceReader
{
    public async Task<CvDocumentSource?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT g.content AS content,
                   CASE WHEN r.in_use THEN r.content ELSE p.content END AS photo,
                   CASE WHEN r.in_use THEN r.content_type ELSE p.content_type END AS photo_type
            FROM global_cvs g
            LEFT JOIN cv_photos p ON p.user_id = g.user_id AND p.user_id = {userId}
            LEFT JOIN cv_photo_retouches r ON r.user_id = g.user_id AND r.user_id = {userId}
            WHERE g.user_id = {userId}
            """).ToListAsync(cancellationToken);
        var row = rows.SingleOrDefault();
        if (row is null)
        {
            return null;
        }

        var photo = row.Photo is null || row.PhotoType is null ? null : new CvImage(row.Photo, row.PhotoType);
        return new CvDocumentSource(CvDocumentJson.Deserialize(row.Content), photo);
    }

    public async Task<CvDocumentSource?> FindTailored(Guid userId, Guid tailoredCvId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT c.document AS content,
                   CASE WHEN r.in_use THEN r.content ELSE p.content END AS photo,
                   CASE WHEN r.in_use THEN r.content_type ELSE p.content_type END AS photo_type
            FROM tailored_cv_contents c
            LEFT JOIN cv_photos p ON p.user_id = c.user_id AND p.user_id = {userId}
            LEFT JOIN cv_photo_retouches r ON r.user_id = c.user_id AND r.user_id = {userId}
            WHERE c.tailored_cv_id = {tailoredCvId} AND c.user_id = {userId}
            """).ToListAsync(cancellationToken);
        var row = rows.SingleOrDefault();
        if (row is null)
        {
            return null;
        }

        var photo = row.Photo is null || row.PhotoType is null ? null : new CvImage(row.Photo, row.PhotoType);
        return new CvDocumentSource(CvDocumentJson.Deserialize(row.Content), photo);
    }

    private sealed class Row
    {
        public string Content { get; set; } = "";
        public byte[]? Photo { get; set; }
        public string? PhotoType { get; set; }
    }
}
/// <summary>UC-048 : deux tables (réglages et couleurs) : SQL pur paramétré, filtré par le compte du jeton dans chacune.</summary>
internal sealed class SqlCvStyleReader(CvIaDbContext db) : ICvStyleReader
{
    public async Task<CvStyleSettings?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT s.font AS font, s.text_size AS text_size, s.spacing AS spacing, s.photo_shape AS photo_shape,
                   c.accent AS accent, c.text_color AS text_color, c.background AS background
            FROM cv_styles s
            JOIN cv_style_colors c ON c.user_id = s.user_id AND c.user_id = {userId}
            WHERE s.user_id = {userId}
            """).ToListAsync(cancellationToken);
        var row = rows.SingleOrDefault();
        return row is null
            ? null
            : new CvStyleSettings(row.Font, row.TextSize, row.Spacing, row.PhotoShape, row.Accent, row.TextColor, row.Background);
    }

    private sealed class Row
    {
        public string Font { get; set; } = "";
        public string TextSize { get; set; } = "";
        public string Spacing { get; set; } = "";
        public string PhotoShape { get; set; } = "";
        public string? Accent { get; set; }
        public string? TextColor { get; set; }
        public string? Background { get; set; }
    }
}