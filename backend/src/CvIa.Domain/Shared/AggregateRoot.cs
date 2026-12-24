namespace CvIa.Domain.Shared;

public abstract class AggregateRoot : Aggregate
{
    protected AggregateRoot(Guid id)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        Id = id;
    }

    protected AggregateRoot(Guid id, int version)
        : base(version)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        Id = id;
    }

    public Guid Id { get; }
}