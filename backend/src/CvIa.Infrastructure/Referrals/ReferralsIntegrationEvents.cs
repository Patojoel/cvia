using CvIa.Domain.Referrals;
using CvIa.Infrastructure.Shared.Outbox;

namespace CvIa.Infrastructure.Referrals;

/// <summary>Les événements d'intégration du module : le contrat <c>Type</c> vers le type C#.</summary>
internal static class ReferralsIntegrationEvents
{
    public static IntegrationEventTypes Register(IntegrationEventTypes types) => types
        .Add<ReferralRewarded>(ReferralRewarded.EventType);
}