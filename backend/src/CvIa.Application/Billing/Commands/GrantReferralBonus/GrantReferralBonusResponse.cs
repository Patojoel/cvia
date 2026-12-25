namespace CvIa.Application.Billing.Commands.GrantReferralBonus;

public sealed record GrantReferralBonusResponse(Guid UserId, int GrantedCredits);