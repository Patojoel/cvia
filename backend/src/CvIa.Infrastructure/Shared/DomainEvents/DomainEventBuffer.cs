using CvIa.Application.Shared;
using CvIa.Domain.Shared;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.Shared.DomainEvents;

/// <summary>
/// Les événements de domaine synchrones de la portée, en attente de leurs abonnés. Le dispatcher les distribue après le handler,
/// avant d'écrire : ce que font les abonnés réussit ou échoue avec la commande.
/// </summary>
internal sealed class DomainEventBuffer
{
    private readonly Queue<IDomainEvent> _pending = new();

    public void Add(IDomainEvent domainEvent) => _pending.Enqueue(domainEvent);

    public void Clear() => _pending.Clear();

    /// <summary>À appeler là où personne ne distribuera : un fait resté en attente serait perdu en silence.</summary>
    public void EnsureEmpty()
    {
        if (_pending.TryPeek(out var domainEvent))
        {
            throw new InvalidOperationException($"Événement synchrone jamais distribué : {domainEvent.GetType().Name}.");
        }
    }

    /// <summary>Distribue jusqu'à épuisement : un abonné peut faire naître d'autres événements.</summary>
    public async Task Publish(IServiceProvider subscribers, CancellationToken cancellationToken)
    {
        while (_pending.TryDequeue(out var domainEvent))
        {
            var heard = false;
            foreach (var contract in ContractsOf(domainEvent.GetType()))
            {
                var call = (SubscriberCall)Activator.CreateInstance(typeof(SubscriberCall<>).MakeGenericType(contract))!;
                heard |= await call.Publish(domainEvent, subscribers, cancellationToken);
            }

            // Un fait synchrone sans abonné serait perdu en silence (câblage oublié).
            if (!heard)
            {
                throw new InvalidOperationException($"Aucun abonné synchrone pour {domainEvent.GetType().Name}.");
            }
        }
    }

    private static IEnumerable<Type> ContractsOf(Type eventType) =>
        eventType.GetInterfaces().Where(typeof(IDomainEvent).IsAssignableFrom).Prepend(eventType);

    private abstract class SubscriberCall
    {
        public abstract Task<bool> Publish(IDomainEvent domainEvent, IServiceProvider subscribers, CancellationToken cancellationToken);
    }

    private sealed class SubscriberCall<TEvent> : SubscriberCall
        where TEvent : IDomainEvent
    {
        public override async Task<bool> Publish(IDomainEvent domainEvent, IServiceProvider subscribers, CancellationToken cancellationToken)
        {
            var heard = false;
            foreach (var subscriber in subscribers.GetServices<IDomainEventSubscriber<TEvent>>())
            {
                await subscriber.Handle((TEvent)domainEvent, cancellationToken);
                heard = true;
            }

            return heard;
        }
    }
}