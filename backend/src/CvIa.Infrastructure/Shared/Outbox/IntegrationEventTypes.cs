using CvIa.Domain.Shared;

namespace CvIa.Infrastructure.Shared.Outbox;

/// <summary>Registre explicite <c>Type</c> (le contrat, ex. "identity.user_registered") vers le type C# de l'événement.</summary>
public sealed class IntegrationEventTypes
{
    private readonly Dictionary<string, Type> _byName = new(StringComparer.Ordinal);

    public IntegrationEventTypes Add<TEvent>(string type)
        where TEvent : IIntegrationEvent
    {
        if (_byName.TryGetValue(type, out var known) && known != typeof(TEvent))
        {
            throw new InvalidOperationException($"Le type d'événement '{type}' est déjà pris par {known.Name}.");
        }

        _byName[type] = typeof(TEvent);
        return this;
    }

    public bool TryResolve(string type, out Type clrType) => _byName.TryGetValue(type, out clrType!);
}