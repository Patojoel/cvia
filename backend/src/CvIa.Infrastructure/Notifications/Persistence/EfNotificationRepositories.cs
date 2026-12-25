using CvIa.Domain.Notifications;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Notifications.Persistence;

internal sealed class EfPushSubscriptionRepository(CvIaDbContext db) : IPushSubscriptionRepository
{
    public async Task<IReadOnlyList<PushSubscription>> ListOfOwner(Guid userId, CancellationToken cancellationToken) =>
        await db.PushSubscriptions.AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderBy(s => s.CreatedAt)
            .Select(s => new PushSubscription(s.Id, s.UserId, s.Endpoint, s.CreatedAt))
            .ToListAsync(cancellationToken);

    public async Task Save(PushSubscription subscription, CancellationToken cancellationToken)
    {
        // L'adresse est un secret du navigateur : la connaître, c'est être ce navigateur. Elle passe donc d'un compte à l'autre.
        await db.PushSubscriptions
            .Where(s => s.Endpoint == subscription.Endpoint || (s.Id == subscription.Id && s.UserId == subscription.UserId))
            .ExecuteDeleteAsync(cancellationToken);
        db.PushSubscriptions.Add(new PushSubscriptionRecord
        {
            Id = subscription.Id,
            UserId = subscription.UserId,
            Endpoint = subscription.Endpoint,
            CreatedAt = subscription.CreatedAt,
        });
    }

    public Task Delete(Guid userId, Guid id, CancellationToken cancellationToken) =>
        db.PushSubscriptions.Where(s => s.Id == id && s.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}

/// <summary>Clé (compte, jour) : le deuxième tour du même jour est refusé par la base.</summary>
internal sealed class EfDailyNoticeRepository(CvIaDbContext db) : IDailyNoticeRepository
{
    public Task<bool> Exists(Guid userId, DateOnly day, CancellationToken cancellationToken) =>
        db.DailyNotices.AnyAsync(n => n.UserId == userId && n.Day == day, cancellationToken);

    public Task Add(DailyNotice notice, CancellationToken cancellationToken)
    {
        db.DailyNotices.Add(new DailyNoticeRecord
        {
            UserId = notice.UserId,
            Day = notice.Day,
            Offers = notice.Offers,
            Deadlines = notice.Deadlines,
            RecordedAt = notice.RecordedAt,
        });
        return Task.CompletedTask;
    }
}

internal sealed class EfDeadlineReminders(CvIaDbContext db) : IDeadlineReminders
{
    public async Task<bool> AreOn(Guid userId, CancellationToken cancellationToken) =>
        !await db.DeadlineReminderOptouts.AnyAsync(o => o.UserId == userId, cancellationToken);

    public async Task Set(Guid userId, bool isOn, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (isOn)
        {
            await db.DeadlineReminderOptouts.Where(o => o.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        }
        else if (await AreOn(userId, cancellationToken))
        {
            db.DeadlineReminderOptouts.Add(new DeadlineReminderOptoutRecord { UserId = userId, CreatedAt = now });
        }
    }
}