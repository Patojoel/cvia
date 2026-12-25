using CvIa.Application.Billing.Commands.GrantReferralBonus;
using CvIa.Application.Shared;
using CvIa.Domain.Referrals;

namespace CvIa.Application.Billing.Subscribers;

/// <summary>UC-106 : les crédits du filleul (<c>referral.rewarded</c>). Le parrain a son propre consommateur : un compte par transaction.</summary>
public sealed class WhenReferralRewardedForReferred(ICommandDispatcher commands) : IIntegrationEventConsumer<ReferralRewarded>
{
    public string Name => "billing.referral_bonus_referred";

    public Task Handle(ReferralRewarded integrationEvent, CancellationToken cancellationToken) =>
        commands.Send(new GrantReferralBonusCommand(integrationEvent.UserId, integrationEvent.PaymentId, integrationEvent.Credits), cancellationToken);
}

/// <summary>UC-106 : les crédits du parrain, rien s'il a atteint son plafond (R5).</summary>
public sealed class WhenReferralRewardedForReferrer(ICommandDispatcher commands) : IIntegrationEventConsumer<ReferralRewarded>
{
    public string Name => "billing.referral_bonus_referrer";

    public Task Handle(ReferralRewarded integrationEvent, CancellationToken cancellationToken) => integrationEvent.ReferrerCredits <= 0
        ? Task.CompletedTask
        : commands.Send(
            new GrantReferralBonusCommand(integrationEvent.ReferrerId, integrationEvent.UserId, integrationEvent.ReferrerCredits), cancellationToken);
}