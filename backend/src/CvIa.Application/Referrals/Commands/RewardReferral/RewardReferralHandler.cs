using CvIa.Application.Shared;
using CvIa.Domain.Referrals;

namespace CvIa.Application.Referrals.Commands.RewardReferral;

public sealed class RewardReferralHandler(IReferralRepository referrals, TimeProvider clock) : ICommandHandler<RewardReferralCommand, RewardReferralResponse>
{
    public async Task<RewardReferralResponse> Handle(RewardReferralCommand command, CancellationToken cancellationToken)
    {
        if (await referrals.FindOfReferred(command.UserId, cancellationToken) is not { Reward: null } referral)
        {
            return new RewardReferralResponse(command.UserId, IsRewarded: false);
        }

        var now = clock.GetUtcNow();
        var recentRewards = await referrals.CountRewardsSince(referral.ReferrerId, now - ReferralRules.RewardWindow, cancellationToken);
        referral.RewardFor(command.PaymentId, recentRewards, now);
        await referrals.Save(referral, cancellationToken);
        return new RewardReferralResponse(command.UserId, IsRewarded: true);
    }
}