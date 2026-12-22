using CvIa.Domain.Documents;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Documents.Persistence;

/// <summary>UC-048 : un agrégat sur deux tables 1-1 (réglages, couleurs), écrites ensemble.</summary>
internal sealed class EfCvStyleRepository(CvIaDbContext db) : ICvStyleRepository
{
    public async Task<CvStyle?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var record = await db.CvStyles.SingleOrDefaultAsync(s => s.UserId == userId, cancellationToken);
        if (record is null)
        {
            return null;
        }

        var colors = await db.CvStyleColors.SingleAsync(c => c.UserId == userId, cancellationToken);
        var settings = new CvStyleSettings(
            record.Font, record.TextSize, record.Spacing, record.PhotoShape, colors.Accent, colors.TextColor, colors.Background);
        return CvStyle.Restore(record.UserId, settings, record.UpdatedAt, record.Version);
    }

    public Task Save(CvStyle style, CancellationToken cancellationToken)
    {
        var settings = style.Settings;
        if (style.IsNew)
        {
            db.CvStyles.Add(new CvStyleRecord
            {
                UserId = style.UserId,
                Font = settings.Font,
                TextSize = settings.TextSize,
                Spacing = settings.Spacing,
                PhotoShape = settings.PhotoShape,
                UpdatedAt = style.UpdatedAt,
                Version = 0,
            });
            db.CvStyleColors.Add(new CvStyleColorsRecord
            {
                UserId = style.UserId,
                Accent = settings.Accent,
                TextColor = settings.TextColor,
                Background = settings.Background,
            });
        }
        else
        {
            var record = db.CvStyles.Local.Single(s => s.UserId == style.UserId);
            var colors = db.CvStyleColors.Local.Single(c => c.UserId == style.UserId);
            record.Font = settings.Font;
            record.TextSize = settings.TextSize;
            record.Spacing = settings.Spacing;
            record.PhotoShape = settings.PhotoShape;
            record.UpdatedAt = style.UpdatedAt;
            colors.Accent = settings.Accent;
            colors.TextColor = settings.TextColor;
            colors.Background = settings.Background;
            db.Entry(record).Property(s => s.Version).OriginalValue = style.Version;
            record.Version = style.Version + 1;
        }

        return Task.CompletedTask;
    }

    public Task Delete(CvStyle style, CancellationToken cancellationToken)
    {
        var record = db.CvStyles.Local.Single(s => s.UserId == style.UserId);
        db.Entry(record).Property(s => s.Version).OriginalValue = style.Version;
        db.CvStyleColors.Remove(db.CvStyleColors.Local.Single(c => c.UserId == style.UserId));
        db.CvStyles.Remove(record);
        return Task.CompletedTask;
    }
}