using CvIa.Application.Cv;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>
/// Un CV adapté s'insère (INSERT strict), puis change avec la <c>version</c> lue ; son contenu s'écrit quand il change, et chaque changement
/// ajoute une version (UC-065, 20 gardées).
/// </summary>
internal sealed class EfTailoredCvRepository(CvIaDbContext db, IIdGenerator ids, TimeProvider clock) : ITailoredCvRepository
{
    public async Task<TailoredCv?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var record = await db.TailoredCvs.SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId, cancellationToken);
        if (record is null)
        {
            return null;
        }

        var content = await db.TailoredCvContents.SingleOrDefaultAsync(c => c.TailoredCvId == id && c.UserId == userId, cancellationToken);
        var source = content is null
            ? null
            : await db.TailoredCvSources.SingleOrDefaultAsync(s => s.TailoredCvId == id && s.UserId == userId, cancellationToken);
        return TailoredCv.Restore(
            record.Id, record.UserId, record.OfferId, record.JobId, record.Title, record.CreatedAt,
            content is null
                ? null
                : new TailoredCvContent(CvDocumentJson.Deserialize(content.Document), content.Language, content.ScoreBefore, content.ScoreAfter)
                {
                    Source = source is null ? null : new TailoredCvSource(CvDocumentJson.Deserialize(source.Document), TailoringJson.Changes(source.Changes)),
                },
            record.Version);
    }

    public Task<int> CountOfOwner(Guid userId, CancellationToken cancellationToken) =>
        db.TailoredCvs.CountAsync(c => c.UserId == userId, cancellationToken);

    public async Task Save(TailoredCv cv, CancellationToken cancellationToken)
    {
        TailoredCvRecord record;
        if (cv.IsNew)
        {
            record = new TailoredCvRecord { Id = cv.Id, UserId = cv.UserId, OfferId = cv.OfferId, JobId = cv.JobId, CreatedAt = cv.CreatedAt };
            db.TailoredCvs.Add(record);
        }
        else
        {
            record = db.TailoredCvs.Local.Single(c => c.Id == cv.Id);
            db.Entry(record).Property(c => c.Version).OriginalValue = cv.Version;
            record.Version = cv.Version + 1;
        }

        record.Title = cv.Title;
        if (cv.IsContentChanged && cv.Content is { } content)
        {
            var row = db.TailoredCvContents.Local.SingleOrDefault(c => c.TailoredCvId == cv.Id);
            if (row is null)
            {
                row = new TailoredCvContentRecord { TailoredCvId = cv.Id, UserId = cv.UserId };
                db.TailoredCvContents.Add(row);
            }

            row.Document = CvDocumentJson.Serialize(content.Document);
            row.SchemaVersion = CvDocument.SchemaVersion;
            row.Language = content.Language;
            row.ScoreBefore = content.ScoreBefore;
            row.ScoreAfter = content.ScoreAfter;

            SaveSource(cv, content.Source);
            if (cv.ContentReason == TailoredCvVersionReasons.Generated)
            {
                await db.TailoredCvCompletedSteps.Where(s => s.TailoredCvId == cv.Id && s.UserId == cv.UserId).ExecuteDeleteAsync(cancellationToken);
            }

            await CvVersions.KeepRecent(db, "tailored_cv_versions", cv.UserId, cv.Id, cancellationToken);
            db.TailoredCvVersions.Add(new TailoredCvVersionRecord
            {
                Id = ids.NewId(),
                TailoredCvId = cv.Id,
                UserId = cv.UserId,
                Document = row.Document,
                SchemaVersion = CvDocument.SchemaVersion,
                Reason = cv.ContentReason!,
                CreatedAt = clock.GetUtcNow(),
            });
        }
    }

    public Task SaveScores(TailoredCv cv, int? before, int after, CancellationToken cancellationToken)
    {
        var row = db.TailoredCvContents.Local.Single(c => c.TailoredCvId == cv.Id);
        row.ScoreBefore = before;
        row.ScoreAfter = after;
        return Task.CompletedTask;
    }

    public async Task<CvDocument?> FindVersion(Guid userId, Guid tailoredCvId, Guid versionId, CancellationToken cancellationToken)
    {
        var document = await db.TailoredCvVersions.AsNoTracking()
            .Where(v => v.Id == versionId && v.TailoredCvId == tailoredCvId && v.UserId == userId)
            .Select(v => v.Document)
            .SingleOrDefaultAsync(cancellationToken);
        return document is null ? null : CvDocumentJson.Deserialize(document);
    }

    public async Task SaveStep(TailoredCv cv, string step, CancellationToken cancellationToken)
    {
        var redone = TailoringSteps.All.SkipWhile(s => s != step).Skip(1).ToList();
        var rows = await db.TailoredCvCompletedSteps.Where(s => s.TailoredCvId == cv.Id && s.UserId == cv.UserId).ToListAsync(cancellationToken);
        db.TailoredCvCompletedSteps.RemoveRange(rows.Where(row => redone.Contains(row.Step)));
        var current = rows.SingleOrDefault(row => row.Step == step);
        if (current is null)
        {
            current = new TailoredCvCompletedStepRecord { TailoredCvId = cv.Id, Step = step, UserId = cv.UserId };
            db.TailoredCvCompletedSteps.Add(current);
        }

        current.CompletedAt = clock.GetUtcNow();
    }

    private void SaveSource(TailoredCv cv, TailoredCvSource? source)
    {
        if (source is null)
        {
            return;
        }

        var row = db.TailoredCvSources.Local.SingleOrDefault(s => s.TailoredCvId == cv.Id);
        if (row is null)
        {
            row = new TailoredCvSourceRecord { TailoredCvId = cv.Id, UserId = cv.UserId, CreatedAt = clock.GetUtcNow() };
            db.TailoredCvSources.Add(row);
        }

        row.Document = CvDocumentJson.Serialize(source.Original);
        row.SchemaVersion = CvDocument.SchemaVersion;
        row.Changes = TailoringJson.Serialize(source.Changes);
    }

    public Task Delete(TailoredCv cv, CancellationToken cancellationToken)
    {
        var record = db.TailoredCvs.Local.Single(c => c.Id == cv.Id);
        db.Entry(record).Property(c => c.Version).OriginalValue = cv.Version;
        db.TailoredCvs.Remove(record);
        if (db.TailoredCvContents.Local.SingleOrDefault(c => c.TailoredCvId == cv.Id) is { } content)
        {
            db.TailoredCvContents.Remove(content);
        }

        return Task.CompletedTask;
    }
}