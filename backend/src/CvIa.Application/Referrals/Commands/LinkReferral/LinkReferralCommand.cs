using CvIa.Application.Shared;

namespace CvIa.Application.Referrals.Commands.LinkReferral;

/// <summary>UC-105 R2 : rattache un nouveau compte au parrain dont il a donné le code.</summary>
public sealed record LinkReferralCommand(Guid UserId, string Code) : ICommand<LinkReferralResponse>;