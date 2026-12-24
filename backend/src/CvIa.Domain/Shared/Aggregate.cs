using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Shared;

/// <summary>
/// Le socle d'une racine d'agrégat, sans sa clé : événements, version et nouveauté. <see cref="AggregateRoot"/> y ajoute la clé
/// <c>Guid</c> ; un agrégat à clé texte (un pays <c>CM</c>) en hérite directement.
/// </summary>
public abstract class Aggregate
{
    private readonly List<IDomainEvent> _events = [];

    protected Aggregate() => IsNew = true;

    protected Aggregate(int version)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(version);
        Version = version;
    }

    public int Version { get; }

    public bool IsNew { get; }

    /// <summary>Refuse une modification fondée sur une version lue avant une autre écriture.</summary>
    public void ThrowIfStale(int expectedVersion)
    {
        if (expectedVersion != Version)
        {
            throw new ConcurrencyConflictError();
        }
    }

    protected void Record(IDomainEvent domainEvent) => _events.Add(domainEvent);

    public IReadOnlyList<IDomainEvent> PullEvents()
    {
        var copy = _events.ToList();
        _events.Clear();
        return copy;
    }
}