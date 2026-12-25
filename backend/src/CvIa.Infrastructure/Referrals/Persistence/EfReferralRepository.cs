using CvIa.Domain.Referrals;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Referrals.Persistence;

/// <summary>Un parrainage s'insère, puis sa récompense s'insère à son tour : rien ne se modifie.</summary>
internal sealed class EfReferralRepository(CvIaDbContext db, OutboxWriter outbox) : IReferralRepository
{
    public async Task<Referral?> FindOfReferred(Guid userId, CancellationToken cancellationToken)
    {
        if (await db.Referrals.AsNoTracking().SingleOrDefaultAsync(r => r.UserId == userId, cancellationToken) is not { } referral)
        {
            return null;
        }

        var reward = await db.ReferralRewards.AsNoTracking().SingleOrDefaultAsync(r => r.UserId == userId, cancellationToken);
        return Referral.Restore(
            referral.UserId, referral.ReferrerId, referral.ReferredAt,
            reward is null ? null : new ReferralReward(reward.PaymentId, reward.Credits, reward.ReferrerCredits, reward.RewardedAt));
    }

    public Task<int> CountRewardsSince(Guid referrerId, DateTimeOffset since, CancellationToken cancellationToken) =>
        db.ReferralRewards.CountAsync(r => r.ReferrerId == referrerId && r.RewardedAt > since && r.ReferrerCredits > 0, cancellationToken);

    public Task Save(Referral referral, CancellationToken cancellationToken)
    {
        if (referral.IsNew)
        {
            db.Referrals.Add(new ReferralRecord { UserId = referral.Id, ReferrerId = referral.ReferrerId, ReferredAt = referral.ReferredAt });
        }

        var events = referral.PullEvents();
        if (referral.Reward is { } reward && events.Count > 0)
        {
            db.ReferralRewards.Add(new ReferralRewardRecord
            {
                UserId = referral.Id,
                ReferrerId = referral.ReferrerId,
                PaymentId = reward.PaymentId,
                Credits = reward.Credits,
                ReferrerCredits = reward.ReferrerCredits,
                RewardedAt = reward.RewardedAt,
            });
        }

        outbox.Add(events);
        return Task.CompletedTask;
    }
}