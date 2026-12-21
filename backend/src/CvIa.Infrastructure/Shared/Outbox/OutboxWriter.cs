using System.Text.Json;

using CvIa.Application.Shared;
using CvIa.Domain.Shared;
using CvIa.Infrastructure.Shared.Persistence;

namespace CvIa.Infrastructure.Shared.Outbox;

/// <summary>
/// Appelé par chaque <c>Save</c> de repository : les événements d'intégration deviennent des lignes de l'outbox,
/// écrites par le SaveChanges du dispatcher, donc dans la même transaction que l'agrégat.
/// </summary>
internal sealed class OutboxWriter(CvIaDbContext db, IntegrationEventTypes types, IIdGenerator ids, TimeProvider clock)
{
    public void Add(IEnumerable<IDomainEvent> events)
    {
        foreach (var domainEvent in events)
        {
            if (domainEvent is not IIntegrationEvent integrationEvent)
            {
                throw new InvalidOperationException(
                    $"{domainEvent.GetType().Name} n'est pas un événement d'intégration et aucun abonné synchrone n'existe encore.");
            }

            if (!types.TryResolve(integrationEvent.Type, out var registered) || registered != integrationEvent.GetType())
            {
                throw new InvalidOperationException(
                    $"L'événement {integrationEvent.GetType().Name} n'est pas enregistré sous le type '{integrationEvent.Type}'.");
            }

            db.OutboxMessages.Add(new OutboxMessageRecord
            {
                Id = ids.NewId(),
                Type = integrationEvent.Type,
                Payload = JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType(), OutboxJson.Options),
                OccurredAt = integrationEvent.OccurredAt,
                NextAttemptAt = clock.GetUtcNow(),
            });
        }
    }
}