namespace CvIa.Application.Referrals.Commands.LinkReferral;

/// <param name="UserId">Le nouveau compte.</param>
/// <param name="IsLinked"><c>false</c> si le code n'existe pas, est le sien, ou si le compte a déjà un parrain.</param>
public sealed record LinkReferralResponse(Guid UserId, bool IsLinked);