using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Outbox;

namespace CvIa.Infrastructure.Cv;

/// <summary>Les événements d'intégration du module : le contrat <c>Type</c> vers le type C#.</summary>
internal static class CvIntegrationEvents
{
    public static IntegrationEventTypes Register(IntegrationEventTypes types) => types
        .Add<GlobalCvDeleted>(GlobalCvDeleted.EventType);
}