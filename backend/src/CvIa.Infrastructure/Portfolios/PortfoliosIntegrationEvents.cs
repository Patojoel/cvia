using CvIa.Domain.Portfolios;
using CvIa.Infrastructure.Shared.Outbox;

namespace CvIa.Infrastructure.Portfolios;

/// <summary>Les événements d'intégration du module : le contrat <c>Type</c> vers le type C#.</summary>
internal static class PortfoliosIntegrationEvents
{
    public static IntegrationEventTypes Register(IntegrationEventTypes types) => types
        .Add<PortfolioDeleted>(PortfolioDeleted.EventType);
}