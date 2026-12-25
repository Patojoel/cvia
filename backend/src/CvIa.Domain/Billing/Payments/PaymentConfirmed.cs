using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing.Payments;

/// <summary>
/// Le fournisseur a confirmé le montant figé : les crédits du pack sont dus (UC-023 R8). <c>Referrals</c> y lit la
/// première recharge d'un filleul (UC-106).
/// </summary>
public sealed record PaymentConfirmed(Guid PaymentId, Guid UserId, int Credits, DateTimeOffset OccurredAt) : IIntegrationEvent
{
    public const string EventType = "billing.payment_confirmed";

    public string Type => EventType;
}