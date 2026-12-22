using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>La photo et sa retouche : deux tables 1-1, une transaction (celle du dispatcher), verrou optimiste sur <c>cv_photos</c>.</summary>
internal sealed class EfCvPhotoRepository(CvIaDbContext db) : ICvPhotoRepository
{
    public async Task<CvPhoto?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var photo = await db.CvPhotos.SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (photo is null)
        {
            return null;
        }

        var retouch = await db.CvPhotoRetouches.SingleOrDefaultAsync(r => r.UserId == userId, cancellationToken);
        return CvPhoto.Restore(
            photo.UserId,
            new CvImage(photo.Content, photo.ContentType),
            photo.UploadedAt,
            retouch is null ? null : new CvRetouch(new CvImage(retouch.Content, retouch.ContentType), retouch.CreatedAt),
            retouch?.InUse ?? false,
            photo.Version);
    }

    public Task Save(CvPhoto photo, CancellationToken cancellationToken)
    {
        if (photo.IsNew)
        {
            db.CvPhotos.Add(new CvPhotoRecord
            {
                UserId = photo.UserId,
                Content = photo.Original.Content,
                ContentType = photo.Original.ContentType,
                UploadedAt = photo.UploadedAt,
                Version = 0,
            });
        }
        else
        {
            var record = db.CvPhotos.Local.Single(p => p.UserId == photo.UserId);
            record.Content = photo.Original.Content;
            record.ContentType = photo.Original.ContentType;
            record.UploadedAt = photo.UploadedAt;
            db.Entry(record).Property(p => p.Version).OriginalValue = photo.Version;
            record.Version = photo.Version + 1;
        }

        SaveRetouch(photo);
        return Task.CompletedTask;
    }

    public Task Delete(CvPhoto photo, CancellationToken cancellationToken)
    {
        var record = db.CvPhotos.Local.Single(p => p.UserId == photo.UserId);
        db.Entry(record).Property(p => p.Version).OriginalValue = photo.Version;
        var retouch = db.CvPhotoRetouches.Local.SingleOrDefault(r => r.UserId == photo.UserId);
        if (retouch is not null)
        {
            db.CvPhotoRetouches.Remove(retouch);
        }

        db.CvPhotos.Remove(record);
        return Task.CompletedTask;
    }

    private void SaveRetouch(CvPhoto photo)
    {
        var record = db.CvPhotoRetouches.Local.SingleOrDefault(r => r.UserId == photo.UserId);
        if (photo.Retouch is not { } retouch)
        {
            if (record is not null)
            {
                db.CvPhotoRetouches.Remove(record);
            }

            return;
        }

        if (record is null)
        {
            db.CvPhotoRetouches.Add(new CvPhotoRetouchRecord
            {
                UserId = photo.UserId,
                Content = retouch.Image.Content,
                ContentType = retouch.Image.ContentType,
                CreatedAt = retouch.CreatedAt,
                InUse = photo.UsesRetouched,
            });
            return;
        }

        if (record.CreatedAt != retouch.CreatedAt)
        {
            record.Content = retouch.Image.Content;
            record.ContentType = retouch.Image.ContentType;
            record.CreatedAt = retouch.CreatedAt;
        }

        record.InUse = photo.UsesRetouched;
    }
}