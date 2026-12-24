using System.Text.Json;

using CvIa.Application.Shared;
using CvIa.Domain.Shared;
using CvIa.Infrastructure.Shared.DomainEvents;
using CvIa.Infrastructure.Shared.Persistence;

namespace CvIa.Infrastructure.Shared.Outbox;

/// <summary>
/// Appelé par chaque <c>Save</c> de repository : les événements d'intégration deviennent des lignes de l'outbox,
/// écrites par le SaveChanges du dispatcher, donc dans la même transaction que l'agrégat. Les autres, et toute action
/// d'administration, attendent leurs abonnés synchrones dans <see cref="DomainEventBuffer"/>.
/// </summary>
internal sealed class OutboxWriter(CvIaDbContext db, IntegrationEventTypes types, IIdGenerator ids, TimeProvider clock, DomainEventBuffer synchronous)
{
    public void Add(IEnumerable<IDomainEvent> events)
    {
        foreach (var domainEvent in events)
        {
            // Une action d'administration se journalise dans la transaction de la commande, même si elle part aussi dans l'outbox.
            if (domainEvent is IAdministrativeAction || domainEvent is not IIntegrationEvent)
            {
                synchronous.Add(domainEvent);
            }

            if (domainEvent is not IIntegrationEvent integrationEvent)
            {
                continue;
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