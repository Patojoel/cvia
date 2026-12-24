using System.Text.Json;

using CvIa.Application.Shared;
using CvIa.Domain.Shared;
using CvIa.Infrastructure.Shared.DomainEvents;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Shared.Outbox;

/// <summary>Un tour du relais : réserver un lot, livrer chaque message à ses consommateurs, puis le clore ou le reprogrammer.</summary>
internal sealed partial class OutboxProcessor(
    IServiceScopeFactory scopes,
    IntegrationEventTypes types,
    IOptions<OutboxOptions> options,
    TimeProvider clock,
    ILogger<OutboxProcessor> logger)
{
    private const int MaxBackoffSeconds = 300;

    /// <summary>Livre un lot de messages échus. Renvoie le nombre de messages pris en charge.</summary>
    public async Task<int> ProcessBatch(CancellationToken cancellationToken)
    {
        var batch = await Reserve(cancellationToken);
        foreach (var message in batch)
        {
            await Deliver(message, cancellationToken);
        }

        return batch.Count;
    }

    /// <summary>Supprime les messages traités depuis plus de <c>RetentionDays</c>, avec leurs lignes de <c>processed_events</c>.</summary>
    public async Task<int> PurgeProcessed(CancellationToken cancellationToken)
    {
        var cutoff = clock.GetUtcNow().AddDays(-options.Value.RetentionDays);
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();

        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await db.ProcessedEvents
                .Where(p => db.OutboxMessages.Any(m => m.Id == p.EventId && m.ProcessedAt < cutoff))
                .ExecuteDeleteAsync(cancellationToken);
            var deleted = await db.OutboxMessages
                .Where(m => m.ProcessedAt != null && m.ProcessedAt < cutoff)
                .ExecuteDeleteAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return deleted;
        });
    }

    private async Task<List<ReservedMessage>> Reserve(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var leaseUntil = now.AddSeconds(options.Value.LeaseSeconds);
        var maxAttempts = options.Value.MaxAttempts;
        var batchSize = options.Value.BatchSize;

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();

        // Une seule instruction : le verrou SKIP LOCKED et le bail (next_attempt_at) sont posés ensemble.
        return await db.Database.SqlQuery<ReservedMessage>($"""
            UPDATE outbox_messages
            SET attempts = attempts + 1, next_attempt_at = {leaseUntil}
            WHERE id IN (
                SELECT id FROM outbox_messages
                WHERE processed_at IS NULL AND attempts < {maxAttempts} AND next_attempt_at <= {now}
                ORDER BY occurred_at
                LIMIT {batchSize}
                FOR UPDATE SKIP LOCKED)
            RETURNING id AS "Id", type AS "Type", payload::text AS "Payload", attempts AS "Attempts"
            """).ToListAsync(cancellationToken);
    }

    private async Task Deliver(ReservedMessage message, CancellationToken cancellationToken)
    {
        var delivered = await TryDeliver(message, cancellationToken);
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        var now = clock.GetUtcNow();

        if (delivered)
        {
            await db.OutboxMessages.Where(m => m.Id == message.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(m => m.ProcessedAt, now), cancellationToken);
            return;
        }

        var backoff = TimeSpan.FromSeconds(Math.Min(1L << Math.Min(message.Attempts, 20), MaxBackoffSeconds));
        var nextAttempt = now + backoff;
        await db.OutboxMessages.Where(m => m.Id == message.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(m => m.NextAttemptAt, nextAttempt), cancellationToken);

        if (message.Attempts >= options.Value.MaxAttempts)
        {
            LogAbandoned(logger, message.Type, message.Id, message.Attempts);
        }
    }

    private async Task<bool> TryDeliver(ReservedMessage message, CancellationToken cancellationToken)
    {
        if (!types.TryResolve(message.Type, out var eventType))
        {
            LogUnknownType(logger, message.Type, message.Id);
            return false;
        }

        try
        {
            var integrationEvent = (IIntegrationEvent?)JsonSerializer.Deserialize(message.Payload, eventType, OutboxJson.Options);
            return integrationEvent is not null && await DeliveryOf(eventType).Run(this, message, integrationEvent, cancellationToken);
        }
        catch (JsonException)
        {
            LogUnreadable(logger, message.Type, message.Id);
            return false;
        }
    }

    private async Task<bool> DeliverToConsumers<TEvent>(ReservedMessage message, TEvent integrationEvent, CancellationToken cancellationToken)
        where TEvent : IIntegrationEvent
    {
        await using var scope = scopes.CreateAsyncScope();
        var consumers = scope.ServiceProvider.GetServices<IIntegrationEventConsumer<TEvent>>().ToList();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        var events = scope.ServiceProvider.GetRequiredService<DomainEventBuffer>();
        var allDelivered = true;

        foreach (var consumer in consumers)
        {
            try
            {
                await DeliverTo(db, events, consumer, message.Id, integrationEvent, cancellationToken);
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                // Frontière du relais : on journalise le type de l'erreur (jamais son texte) et on reprogramme.
                allDelivered = false;
                LogConsumerFailed(logger, consumer.Name, message.Type, message.Id, error.GetType().Name);
            }
        }

        return allDelivered;
    }

    private async Task DeliverTo<TEvent>(
        CvIaDbContext db, DomainEventBuffer events, IIntegrationEventConsumer<TEvent> consumer, Guid eventId, TEvent integrationEvent, CancellationToken cancellationToken)
        where TEvent : IIntegrationEvent
    {
        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            events.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var name = consumer.Name;
            if (await db.ProcessedEvents.AnyAsync(p => p.Consumer == name && p.EventId == eventId, cancellationToken))
            {
                return;
            }

            await consumer.Handle(integrationEvent, cancellationToken);
            // Un consommateur passe par le dispatcher pour ce qui a des abonnés synchrones : sinon tout est annulé.
            events.EnsureEmpty();
            db.ProcessedEvents.Add(new ProcessedEventRecord { Consumer = name, EventId = eventId, ProcessedAt = clock.GetUtcNow() });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    private static EventDelivery DeliveryOf(Type eventType) =>
        (EventDelivery)Activator.CreateInstance(typeof(EventDelivery<>).MakeGenericType(eventType))!;

    private abstract class EventDelivery
    {
        public abstract Task<bool> Run(OutboxProcessor processor, ReservedMessage message, IIntegrationEvent integrationEvent, CancellationToken cancellationToken);
    }

    private sealed class EventDelivery<TEvent> : EventDelivery
        where TEvent : IIntegrationEvent
    {
        public override Task<bool> Run(OutboxProcessor processor, ReservedMessage message, IIntegrationEvent integrationEvent, CancellationToken cancellationToken) =>
            processor.DeliverToConsumers(message, (TEvent)integrationEvent, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox : type d'événement inconnu {EventType} (message {MessageId})")]
    private static partial void LogUnknownType(ILogger logger, string eventType, Guid messageId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox : contenu illisible pour {EventType} (message {MessageId})")]
    private static partial void LogUnreadable(ILogger logger, string eventType, Guid messageId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox : le consommateur {Consumer} a échoué sur {EventType} (message {MessageId}, {ErrorType})")]
    private static partial void LogConsumerFailed(ILogger logger, string consumer, string eventType, Guid messageId, string errorType);

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox : message {MessageId} ({EventType}) abandonné après {Attempts} essais")]
    private static partial void LogAbandoned(ILogger logger, string eventType, Guid messageId, int attempts);

    internal sealed record ReservedMessage(Guid Id, string Type, string Payload, int Attempts);
}