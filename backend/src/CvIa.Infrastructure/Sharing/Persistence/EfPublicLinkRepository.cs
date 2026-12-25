using CvIa.Domain.Sharing;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Sharing.Persistence;

internal sealed class EfPublicLinkRepository(CvIaDbContext db) : IPublicLinkRepository
{
    public async Task<PublicLink?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken) =>
        ToDomain(await db.PublicLinks.SingleOrDefaultAsync(l => l.Id == id && l.UserId == userId, cancellationToken));

    public async Task<PublicLink?> FindOfPage(Guid userId, string kind, Guid? tailoredCvId, CancellationToken cancellationToken) =>
        ToDomain(await db.PublicLinks.SingleOrDefaultAsync(
            l => l.UserId == userId && l.Kind == kind && l.TailoredCvId == tailoredCvId, cancellationToken));

    public Task Save(PublicLink link, CancellationToken cancellationToken)
    {
        if (link.IsNew)
        {
            db.PublicLinks.Add(new PublicLinkRecord
            {
                Id = link.Id,
                UserId = link.UserId,
                Token = link.Token,
                Kind = link.Kind,
                TailoredCvId = link.TailoredCvId,
                ShowsPhone = link.ShowsPhone,
                CreatedAt = link.CreatedAt,
            });
        }
        else
        {
            db.PublicLinks.Local.Single(l => l.Id == link.Id).ShowsPhone = link.ShowsPhone;
        }

        return Task.CompletedTask;
    }

    public Task Delete(PublicLink link, CancellationToken cancellationToken)
    {
        db.PublicLinks.Remove(db.PublicLinks.Local.Single(l => l.Id == link.Id));
        return Task.CompletedTask;
    }

    private static PublicLink? ToDomain(PublicLinkRecord? record) => record is null
        ? null
        : PublicLink.Restore(record.Id, record.UserId, record.Token, record.Kind, record.TailoredCvId, record.ShowsPhone, record.CreatedAt);
}