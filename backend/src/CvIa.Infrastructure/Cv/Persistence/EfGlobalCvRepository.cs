using CvIa.Application.Cv;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>Un CV global s'insère (index unique par compte : R1), puis change avec la <c>version</c> lue (verrou optimiste).</summary>
internal sealed class EfGlobalCvRepository(CvIaDbContext db, OutboxWriter outbox) : IGlobalCvRepository
{
    public async Task<GlobalCv?> FindOfOwner(Guid userId, CancellationToken cancellationToken)
    {
        var record = await db.GlobalCvs.SingleOrDefaultAsync(c => c.UserId == userId, cancellationToken);
        return record is null
            ? null
            : GlobalCv.Restore(record.Id, record.UserId, CvDocumentJson.Deserialize(record.Content), record.UpdatedAt, record.Version);
    }

    public Task<bool> Exists(Guid userId, CancellationToken cancellationToken) =>
        db.GlobalCvs.AnyAsync(c => c.UserId == userId, cancellationToken);

    public Task Save(GlobalCv cv, CancellationToken cancellationToken)
    {
        if (cv.IsNew)
        {
            db.GlobalCvs.Add(new GlobalCvRecord
            {
                Id = cv.Id,
                UserId = cv.UserId,
                Content = CvDocumentJson.Serialize(cv.Document),
                SchemaVersion = CvDocument.SchemaVersion,
                UpdatedAt = cv.UpdatedAt,
                Version = 0,
            });
        }
        else
        {
            var record = db.GlobalCvs.Local.Single(c => c.Id == cv.Id);
            record.Content = CvDocumentJson.Serialize(cv.Document);
            record.SchemaVersion = CvDocument.SchemaVersion;
            record.UpdatedAt = cv.UpdatedAt;
            db.Entry(record).Property(c => c.Version).OriginalValue = cv.Version;
            record.Version = cv.Version + 1;
        }

        return Task.CompletedTask;
    }

    public Task Delete(GlobalCv cv, CancellationToken cancellationToken)
    {
        var record = db.GlobalCvs.Local.Single(c => c.Id == cv.Id);
        db.Entry(record).Property(c => c.Version).OriginalValue = cv.Version;
        db.GlobalCvs.Remove(record);
        outbox.Add(cv.PullEvents());
        return Task.CompletedTask;
    }
}