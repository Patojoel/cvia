using CvIa.Application.Cv;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Persistence;

internal sealed class EfCvDraftRepository(CvIaDbContext db) : ICvDraftRepository
{
    public async Task<CvDraft?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var record = await db.CvDrafts.SingleOrDefaultAsync(d => d.UserId == userId, cancellationToken);
        return record is null
            ? null
            : CvDraft.Restore(record.UserId, CvDocumentJson.Deserialize(record.Content), record.Step, record.UpdatedAt, record.Version);
    }

    public Task Save(CvDraft draft, CancellationToken cancellationToken)
    {
        if (draft.IsNew)
        {
            db.CvDrafts.Add(new CvDraftRecord
            {
                UserId = draft.UserId,
                Content = CvDocumentJson.Serialize(draft.Document),
                Step = draft.Step,
                UpdatedAt = draft.UpdatedAt,
                Version = 0,
            });
        }
        else
        {
            var record = db.CvDrafts.Local.Single(d => d.UserId == draft.UserId);
            record.Content = CvDocumentJson.Serialize(draft.Document);
            record.Step = draft.Step;
            record.UpdatedAt = draft.UpdatedAt;
            db.Entry(record).Property(d => d.Version).OriginalValue = draft.Version;
            record.Version = draft.Version + 1;
        }

        return Task.CompletedTask;
    }

    public async Task Delete(Guid userId, CancellationToken cancellationToken)
    {
        var record = db.CvDrafts.Local.SingleOrDefault(d => d.UserId == userId)
            ?? await db.CvDrafts.SingleOrDefaultAsync(d => d.UserId == userId, cancellationToken);
        if (record is not null)
        {
            db.CvDrafts.Remove(record);
        }
    }
}