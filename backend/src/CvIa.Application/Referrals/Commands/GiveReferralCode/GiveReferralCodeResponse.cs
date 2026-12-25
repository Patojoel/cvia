namespace CvIa.Application.Referrals.Commands.GiveReferralCode;

/// <param name="UserId">Le compte.</param>
/// <param name="IsGiven"><c>false</c> si le compte avait déjà son code.</param>
public sealed record GiveReferralCodeResponse(Guid UserId, bool IsGiven);