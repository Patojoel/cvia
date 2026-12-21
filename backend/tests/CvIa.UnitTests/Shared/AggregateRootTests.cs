using CvIa.Domain.Shared;

namespace CvIa.UnitTests.Shared;

public sealed class AggregateRootTests
{
    private static readonly Guid SomeId = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");

    [Fact]
    public void Gives_back_the_recorded_events_in_order()
    {
        var aggregate = new SampleAggregate(SomeId);
        aggregate.DoTwice();

        var events = aggregate.PullEvents();

        Assert.Equal([new SomethingHappened(1), new SomethingHappened(2)], events);
    }

    [Fact]
    public void Gives_back_each_event_only_once()
    {
        var aggregate = new SampleAggregate(SomeId);
        aggregate.DoTwice();
        aggregate.PullEvents();

        var eventsPulledAgain = aggregate.PullEvents();

        Assert.Empty(eventsPulledAgain);
    }

    [Fact]
    public void A_created_aggregate_is_new_and_starts_at_version_zero()
    {
        var aggregate = new SampleAggregate(SomeId);

        Assert.True(aggregate.IsNew);
        Assert.Equal(0, aggregate.Version);
        Assert.Equal(SomeId, aggregate.Id);
    }

    [Fact]
    public void A_reloaded_aggregate_is_not_new_and_keeps_its_version()
    {
        var aggregate = new SampleAggregate(SomeId, version: 3);

        Assert.False(aggregate.IsNew);
        Assert.Equal(3, aggregate.Version);
    }

    [Fact]
    public void A_reloaded_aggregate_at_version_zero_is_still_not_new()
    {
        var aggregate = new SampleAggregate(SomeId, version: 0);

        Assert.False(aggregate.IsNew);
    }

    [Fact]
    public void Refuses_an_empty_id()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SampleAggregate(Guid.Empty));
    }

    [Fact]
    public void Refuses_a_negative_version()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SampleAggregate(SomeId, version: -1));
    }

    private sealed record SomethingHappened(int Order) : IDomainEvent
    {
        public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UnixEpoch;
    }

    private sealed class SampleAggregate : AggregateRoot
    {
        public SampleAggregate(Guid id) : base(id)
        {
        }

        public SampleAggregate(Guid id, int version) : base(id, version)
        {
        }

        public void DoTwice()
        {
            Record(new SomethingHappened(1));
            Record(new SomethingHappened(2));
        }
    }
}