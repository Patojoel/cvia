using CvIa.Domain.Shared;

namespace CvIa.Domain.Referrals;

/// <summary>
/// UC-106 : un filleul a fait sa première recharge. <c>Billing</c> donne ses crédits à chacun, dans deux transactions séparées.
/// <paramref name="ReferrerCredits"/> : 0 si le parrain a atteint son plafond.
/// </summary>
public sealed record ReferralRewarded(
    Guid UserId, Guid ReferrerId, Guid PaymentId, int Credits, int ReferrerCredits, DateTimeOffset OccurredAt) : IIntegrationEvent
{
    public const string EventType = "referral.rewarded";

    public string Type => EventType;
}