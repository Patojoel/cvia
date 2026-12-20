namespace CvIa.Domain.Shared;

public abstract class AggregateRoot
{
    private readonly List<IDomainEvent> _events = [];

    protected AggregateRoot(Guid id)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        Id = id;
        IsNew = true;
    }

    protected AggregateRoot(Guid id, int version)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfNegative(version);
        Id = id;
        Version = version;
    }

    public Guid Id { get; }

    public int Version { get; }

    public bool IsNew { get; }

    protected void Record(IDomainEvent domainEvent) => _events.Add(domainEvent);

    public IReadOnlyList<IDomainEvent> PullEvents()
    {
        var copy = _events.ToList();
        _events.Clear();
        return copy;
    }
}