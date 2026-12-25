using CvIa.Application.Shared;

namespace CvIa.Application.Referrals.Commands.RewardReferral;

/// <summary>UC-106 : une recharge confirmée de <paramref name="UserId"/>. Envoyée par le consommateur de <c>billing.payment_confirmed</c>.</summary>
public sealed record RewardReferralCommand(Guid UserId, Guid PaymentId) : ICommand<RewardReferralResponse>;