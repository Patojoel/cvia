using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>Une lettre s'insère, puis change avec la <c>version</c> lue ; chaque nouveau texte ajoute une version (20 gardées, UC-065).</summary>
internal sealed class EfCoverLetterRepository(CvIaDbContext db, IIdGenerator ids) : ICoverLetterRepository
{
    public async Task<CoverLetter?> FindOfOwner(Guid userId, Guid tailoredCvId, CancellationToken cancellationToken)
    {
        var record = await db.CoverLetters.SingleOrDefaultAsync(l => l.TailoredCvId == tailoredCvId && l.UserId == userId, cancellationToken);
        return record is null
            ? null
            : CoverLetter.Restore(record.TailoredCvId, record.UserId, record.JobId, record.Tone, record.Body, record.UpdatedAt, record.Version);
    }

    public async Task Save(CoverLetter letter, CancellationToken cancellationToken)
    {
        CoverLetterRecord record;
        if (letter.IsNewLetter)
        {
            record = new CoverLetterRecord { TailoredCvId = letter.Id, UserId = letter.UserId };
            db.CoverLetters.Add(record);
        }
        else
        {
            record = db.CoverLetters.Local.Single(l => l.TailoredCvId == letter.Id);
            db.Entry(record).Property(l => l.Version).OriginalValue = letter.Version;
            record.Version = letter.Version + 1;
        }

        record.JobId = letter.JobId;
        record.Tone = letter.Tone;
        record.Body = letter.Body;
        record.UpdatedAt = letter.UpdatedAt;
        if (letter.BodyReason is { } reason && letter.Body is { } body)
        {
            await CvVersions.KeepRecent(db, "cover_letter_versions", letter.UserId, letter.Id, cancellationToken);
            db.CoverLetterVersions.Add(new CoverLetterVersionRecord
            {
                Id = ids.NewId(),
                TailoredCvId = letter.Id,
                UserId = letter.UserId,
                Body = body,
                Tone = letter.Tone,
                Reason = reason,
                CreatedAt = letter.UpdatedAt,
            });
        }
    }

    public async Task<CoverLetterVersion?> FindVersion(Guid userId, Guid tailoredCvId, Guid versionId, CancellationToken cancellationToken) =>
        await db.CoverLetterVersions.AsNoTracking()
            .Where(v => v.Id == versionId && v.TailoredCvId == tailoredCvId && v.UserId == userId)
            .Select(v => new CoverLetterVersion(v.Body, v.Tone))
            .SingleOrDefaultAsync(cancellationToken);
}