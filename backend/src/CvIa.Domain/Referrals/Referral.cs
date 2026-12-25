using CvIa.Domain.Shared;

namespace CvIa.Domain.Referrals;

/// <summary>
/// UC-105, UC-106 : un filleul (clé : son <c>UserId</c>, il n'a qu'un parrain) et, après sa première recharge, la récompense. Elle n'est
/// donnée qu'une fois (R4).
/// </summary>
public sealed class Referral : AggregateRoot
{
    private Referral(Guid userId, Guid referrerId, DateTimeOffset referredAt)
        : base(userId)
    {
        ReferrerId = referrerId;
        ReferredAt = referredAt;
    }

    private Referral(Guid userId, Guid referrerId, DateTimeOffset referredAt, ReferralReward? reward)
        : base(userId, version: 0)
    {
        ReferrerId = referrerId;
        ReferredAt = referredAt;
        Reward = reward;
    }

    public Guid ReferrerId { get; }

    public DateTimeOffset ReferredAt { get; }

    public ReferralReward? Reward { get; private set; }

    /// <summary>R2 : le code d'un autre compte. Le sien ne compte pas.</summary>
    public static Referral? Link(Guid userId, Guid referrerId, DateTimeOffset now) =>
        userId == referrerId ? null : new Referral(userId, referrerId, now);

    public static Referral Restore(Guid userId, Guid referrerId, DateTimeOffset referredAt, ReferralReward? reward) =>
        new(userId, referrerId, referredAt, reward);

    /// <summary>
    /// R3 à R5 : la première recharge confirmée du filleul. Rend <c>false</c>, sans rien changer, si la récompense est déjà donnée.
    /// <paramref name="recentRewards"/> : les récompenses du parrain pendant <see cref="ReferralRules.RewardWindow"/>.
    /// </summary>
    public bool RewardFor(Guid paymentId, int recentRewards, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(paymentId, Guid.Empty);
        if (Reward is not null)
        {
            return false;
        }

        var referrerCredits = recentRewards < ReferralRules.MaxRewardsPerWindow ? ReferralRules.CreditsEach : 0;
        Reward = new ReferralReward(paymentId, ReferralRules.CreditsEach, referrerCredits, now);
        Record(new ReferralRewarded(Id, ReferrerId, paymentId, Reward.Credits, Reward.ReferrerCredits, now));
        return true;
    }
}

/// <summary>Ce que la recharge <paramref name="PaymentId"/> a donné au filleul et à son parrain (0 au-delà du plafond).</summary>
public sealed record ReferralReward(Guid PaymentId, int Credits, int ReferrerCredits, DateTimeOffset RewardedAt);

public interface IReferralRepository
{
    /// <summary>Le parrainage dont ce compte est le filleul, ou <c>null</c>.</summary>
    Task<Referral?> FindOfReferred(Guid userId, CancellationToken cancellationToken);

    Task<int> CountRewardsSince(Guid referrerId, DateTimeOffset since, CancellationToken cancellationToken);

    Task Save(Referral referral, CancellationToken cancellationToken);
}