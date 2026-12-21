using CvIa.Application.Billing.Commands.PurchaseCredits;
using CvIa.Application.Shared;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Subscribers;

/// <summary>UC-023 : un paiement confirmé (<c>billing.payment_confirmed</c>) ajoute ses crédits. <c>processed_events</c> garde ce consommateur (R10).</summary>
public sealed class WhenPaymentConfirmed(ICommandDispatcher commands) : IIntegrationEventConsumer<PaymentConfirmed>
{
    public string Name => "billing.credit_purchase";

    public Task Handle(PaymentConfirmed integrationEvent, CancellationToken cancellationToken) =>
        commands.Send(new PurchaseCreditsCommand(integrationEvent.UserId, integrationEvent.PaymentId, integrationEvent.Credits), cancellationToken);
}