using CvIa.Domain.Billing.Payments;
using CvIa.Infrastructure.Shared.Outbox;

namespace CvIa.Infrastructure.Billing;

/// <summary>Les événements d'intégration du module : le contrat <c>Type</c> vers le type C#.</summary>
internal static class BillingIntegrationEvents
{
    public static IntegrationEventTypes Register(IntegrationEventTypes types) => types
        .Add<PaymentConfirmed>(PaymentConfirmed.EventType);
}