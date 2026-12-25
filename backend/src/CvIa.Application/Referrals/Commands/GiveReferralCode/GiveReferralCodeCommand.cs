using CvIa.Application.Shared;

namespace CvIa.Application.Referrals.Commands.GiveReferralCode;

/// <summary>UC-105 R1 : donne son code à un nouveau compte. Envoyée par le consommateur de <c>identity.user_registered</c>.</summary>
public sealed record GiveReferralCodeCommand(Guid UserId) : ICommand<GiveReferralCodeResponse>;