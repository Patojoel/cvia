using CvIa.Domain.Shared;

namespace CvIa.Application.Shared;

/// <summary>
/// Réagit à un événement d'intégration livré par l'outbox. La livraison peut se répéter : l'effet passe par
/// <see cref="ICommandDispatcher"/>, et le relais le protège par une ligne dans <c>processed_events</c>.
/// </summary>
public interface IIntegrationEventConsumer<TEvent>
    where TEvent : IIntegrationEvent
{
    /// <summary>Nom stable du consommateur : clé de <c>processed_events</c>, il ne se renomme pas.</summary>
    string Name { get; }

    Task Handle(TEvent integrationEvent, CancellationToken cancellationToken);
}