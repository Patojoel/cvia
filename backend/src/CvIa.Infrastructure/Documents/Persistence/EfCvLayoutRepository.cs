using CvIa.Domain.Documents;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Documents.Persistence;

internal sealed class EfCvLayoutRepository(CvIaDbContext db) : ICvLayoutRepository
{
    public async Task<CvLayout?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var record = await db.CvLayouts.SingleOrDefaultAsync(l => l.UserId == userId, cancellationToken);
        return record is null
            ? null
            : CvLayout.Restore(record.UserId, record.Template, record.Format, record.ShowPhoto, record.UpdatedAt, record.Version);
    }

    public Task Save(CvLayout layout, CancellationToken cancellationToken)
    {
        if (layout.IsNew)
        {
            db.CvLayouts.Add(new CvLayoutRecord
            {
                UserId = layout.UserId,
                Template = layout.Template,
                Format = layout.Format,
                ShowPhoto = layout.ShowPhoto,
                UpdatedAt = layout.UpdatedAt,
                Version = 0,
            });
        }
        else
        {
            var record = db.CvLayouts.Local.Single(l => l.UserId == layout.UserId);
            record.Template = layout.Template;
            record.Format = layout.Format;
            record.ShowPhoto = layout.ShowPhoto;
            record.UpdatedAt = layout.UpdatedAt;
            db.Entry(record).Property(l => l.Version).OriginalValue = layout.Version;
            record.Version = layout.Version + 1;
        }

        return Task.CompletedTask;
    }

    public Task Delete(CvLayout layout, CancellationToken cancellationToken)
    {
        var record = db.CvLayouts.Local.Single(l => l.UserId == layout.UserId);
        db.Entry(record).Property(l => l.Version).OriginalValue = layout.Version;
        db.CvLayouts.Remove(record);
        return Task.CompletedTask;
    }
}