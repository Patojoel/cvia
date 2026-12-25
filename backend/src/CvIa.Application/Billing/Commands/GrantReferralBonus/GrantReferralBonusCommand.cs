using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.GrantReferralBonus;

/// <summary>UC-106 : offre les crédits d'un parrainage à un compte. <paramref name="SourceId"/> : la recharge pour le filleul, le filleul pour le parrain.</summary>
public sealed record GrantReferralBonusCommand(Guid UserId, Guid SourceId, int Credits) : ICommand<GrantReferralBonusResponse>, IRetriedOnConcurrencyConflict;