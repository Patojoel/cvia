namespace CvIa.Application.Referrals.Commands.RewardReferral;

/// <param name="UserId">Le compte qui a rechargé.</param>
/// <param name="IsRewarded"><c>false</c> s'il n'a pas de parrain, ou si ce n'est pas sa première recharge.</param>
public sealed record RewardReferralResponse(Guid UserId, bool IsRewarded);