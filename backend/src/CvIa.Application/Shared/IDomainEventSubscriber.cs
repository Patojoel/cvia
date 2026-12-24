using CvIa.Domain.Shared;

namespace CvIa.Application.Shared;

/// <summary>
/// Abonné synchrone d'un événement de domaine, appelé dans la transaction de la commande qui l'a fait naître. <typeparamref name="TEvent"/>
/// peut être une interface : l'abonné reçoit alors tout événement qui l'implémente. Il délègue à une commande, sans logique.
/// </summary>
public interface IDomainEventSubscriber<in TEvent>
    where TEvent : IDomainEvent
{
    Task Handle(TEvent domainEvent, CancellationToken cancellationToken);
}