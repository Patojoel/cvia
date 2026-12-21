using CvIa.Domain.Identity;
using CvIa.Infrastructure.Shared.Outbox;

namespace CvIa.Infrastructure.Identity;

/// <summary>Les événements d'intégration du module : le contrat <c>Type</c> vers le type C#.</summary>
internal static class IdentityIntegrationEvents
{
    public static IntegrationEventTypes Register(IntegrationEventTypes types) => types
        .Add<UserRegistered>(UserRegistered.EventType)
        .Add<PhoneNumberVerified>(PhoneNumberVerified.EventType);
}