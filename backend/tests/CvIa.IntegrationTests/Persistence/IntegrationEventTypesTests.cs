using CvIa.Domain.Shared;
using CvIa.Infrastructure.Shared.Outbox;

namespace CvIa.IntegrationTests.Persistence;

public sealed class IntegrationEventTypesTests
{
    [Fact]
    public void Finds_the_C_sharp_type_of_a_registered_contract_name()
    {
        var types = new IntegrationEventTypes().Add<FirstHappened>("test.first");

        Assert.True(types.TryResolve("test.first", out var type));
        Assert.Equal(typeof(FirstHappened), type);
    }

    [Fact]
    public void Does_not_know_a_name_that_was_never_registered()
    {
        Assert.False(new IntegrationEventTypes().TryResolve("test.first", out _));
    }

    [Fact]
    public void Refuses_to_give_one_contract_name_to_two_different_events()
    {
        var types = new IntegrationEventTypes().Add<FirstHappened>("test.same");

        Assert.Throws<InvalidOperationException>(() => types.Add<SecondHappened>("test.same"));
    }

    [Fact]
    public void Accepts_registering_the_same_event_twice_under_the_same_name()
    {
        var types = new IntegrationEventTypes().Add<FirstHappened>("test.first");

        types.Add<FirstHappened>("test.first");

        Assert.True(types.TryResolve("test.first", out _));
    }

    private sealed record FirstHappened(DateTimeOffset OccurredAt) : IIntegrationEvent
    {
        public string Type => "test.first";
    }

    private sealed record SecondHappened(DateTimeOffset OccurredAt) : IIntegrationEvent
    {
        public string Type => "test.second";
    }
}