using CvIa.Application.JobSearches;
using CvIa.Application.JobSearches.Commands.KeepProviderBudget;
using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.JobSearches;

/// <summary>UC-121 R10 : la recherche chez le fournisseur n'est ouverte que si le budget lu le permet.</summary>
public sealed class JobSearchAvailabilityTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset RenewsAt = new(2027, 1, 24, 0, 0, 0, TimeSpan.Zero);

    private readonly FixedProviderUsage _usage = new();
    private readonly InMemoryProviderBudgets _budgets = new();
    private readonly FakeTimeProvider _clock = new(Now);

    [Fact]
    public async Task Without_a_provider_nothing_is_open()
    {
        _usage.Allowance = null;
        await Keep(used: 0);

        Assert.Equal(new SearchAvailability(HasProvider: false, IsOpen: false, ReopensOn: null), await Read());
    }

    [Fact]
    public async Task Before_any_reading_the_search_is_closed_without_a_date() =>
        Assert.Equal(new SearchAvailability(true, false, null), await Read());

    [Fact]
    public async Task A_budget_with_room_is_open()
    {
        await Keep(used: 0.6743247983053797m);

        Assert.Equal(new SearchAvailability(true, true, null), await Read());
    }

    [Fact]
    public async Task A_spent_budget_closes_until_the_day_it_is_renewed()
    {
        await Keep(used: 4.9m);

        Assert.Equal(new SearchAvailability(true, false, new DateOnly(2027, 1, 24)), await Read());
    }

    [Fact]
    public async Task A_stale_reading_closes_without_a_date()
    {
        await Keep(used: 0);
        _clock.Advance(TimeSpan.FromHours(25));

        Assert.Equal(new SearchAvailability(true, false, null), await Read());
    }

    [Fact]
    public async Task Every_search_launched_since_the_reading_is_taken_from_what_is_left()
    {
        await Keep(used: 4.7m);
        _budgets.Launched.Add(Now.AddMinutes(-11));
        Assert.True((await Read()).IsOpen);

        _budgets.Launched.Add(Now.AddMinutes(-10));
        Assert.True((await Read()).IsOpen);
        _budgets.Launched.Add(Now);

        Assert.False((await Read()).IsOpen);
    }

    [Fact]
    public async Task Closed_only_by_searches_not_yet_billed_it_gives_no_date()
    {
        await Keep(used: 4.8m);
        _budgets.Launched.Add(Now);

        Assert.Equal(new SearchAvailability(true, false, null), await Read());
    }

    [Fact]
    public async Task A_reservation_locks_the_budget()
    {
        await Keep(used: 0);
        var locks = _budgets.Locks;

        await Availability().Reserve(TestContext.Current.CancellationToken);

        Assert.Equal(locks + 1, _budgets.Locks);
    }

    [Fact]
    public async Task An_older_reading_never_replaces_a_newer_one()
    {
        await Keep(used: 4.9m);

        await Keep(used: 0, readAt: Now.AddMinutes(-1));

        Assert.False((await Read()).IsOpen);
    }

    private JobSearchAvailability Availability() => new(_usage, _budgets, _clock);

    private Task<SearchAvailability> Read() => Availability().Read(TestContext.Current.CancellationToken);

    private Task<KeepProviderBudgetResponse> Keep(decimal used, DateTimeOffset? readAt = null) => new KeepProviderBudgetHandler(_budgets).Handle(
        new KeepProviderBudgetCommand(new ProviderUsage(5, used, RenewsAt), readAt ?? Now), TestContext.Current.CancellationToken);
}