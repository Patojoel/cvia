using CvIa.Application.Referrals.Commands.RewardReferral;
using CvIa.Application.Shared;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Referrals.Subscribers;

/// <summary>UC-106 : la première recharge confirmée d'un filleul (<c>billing.payment_confirmed</c>) récompense les deux comptes.</summary>
public sealed class WhenPaymentConfirmed(ICommandDispatcher commands) : IIntegrationEventConsumer<PaymentConfirmed>
{
    public string Name => "referrals.reward";

    public Task Handle(PaymentConfirmed integrationEvent, CancellationToken cancellationToken) =>
        commands.Send(new RewardReferralCommand(integrationEvent.UserId, integrationEvent.PaymentId), cancellationToken);
}