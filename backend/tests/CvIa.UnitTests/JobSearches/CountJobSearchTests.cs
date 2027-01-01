using CvIa.Application.JobSearches;
using CvIa.Application.JobSearches.Commands.CountJobSearch;
using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.JobSearches;

public sealed class CountJobSearchTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid User = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");

    private readonly FakeTimeProvider _clock = new(Now);
    private readonly InMemoryOpenPostings _postings = new("CM", "CA");
    private readonly InMemoryEmptySearches _empty = new();
    private readonly InMemoryProviderBudgets _budgets = new();
    private readonly InMemoryJobSearches _searches = new();

    private Task<JobSearchCountReadModel> Count(JobSearchQuery query) => new CountJobSearchHandler(
            _postings, new FixedTradeNames(("comptable", "2411")), _empty, _searches,
            new JobSearchAvailability(new FixedProviderUsage(), _budgets, _clock), new SequentialIdGenerator(),
            new NightSchedule(TimeZoneInfo.FindSystemTimeZoneById("Africa/Douala"), 0, 5), _clock)
        .Handle(new CountJobSearchCommand(User, query), TestContext.Current.CancellationToken);

    private async Task OpenElsewhere() => await _budgets.Save(
        ProviderBudget.Read(5m, 1m, Now.AddDays(10), Now), TestContext.Current.CancellationToken);

    private static JobSearchQuery Query(string job = "Comptable", string town = "", string country = "CM") =>
        new(job, town, country, "fr", null) { IsRemote = country.Length == 0 };

    [Fact]
    public async Task UC122_R5_a_count_of_zero_is_dated_by_the_day_of_the_service_time_zone()
    {
        // 23 h 30 le 31 janvier en temps universel : déjà le 1er février à Douala.
        _clock.SetUtcNow(new DateTimeOffset(2027, 1, 31, 23, 30, 0, TimeSpan.Zero));

        await Count(Query());

        Assert.Equal(new DateOnly(2027, 2, 1), Assert.Single(_empty.Rows).Day);
    }

    [Fact]
    public async Task UC121_R1_a_ready_country_says_the_numbers_and_the_prices()
    {
        await OpenElsewhere();
        _postings.Totals = _ => new OpenPostingsTotals(6, 2);

        var count = await Count(Query());

        Assert.Equal((true, 6, 2, 0, 0), (count.IsReady, count.Offers, count.ResidentsOnly, count.WholeCountry, count.LongerPeriod));
        Assert.Equal([new JobSearchPrice(6, 3)], count.Prices);
        Assert.Equal(new CountElsewhere(true, null, 4, 2), count.Elsewhere);
        Assert.Empty(_empty.Rows);
    }

    [Fact]
    public async Task UC121_R9_a_country_that_is_not_ready_counts_nothing_and_notes_nothing()
    {
        await OpenElsewhere();

        var count = await Count(Query(country: "GA"));

        Assert.Equal((false, 0, 0, 0), (count.IsReady, count.Offers, count.Elsewhere.Offers, count.Elsewhere.MaxCredits));
        Assert.True(count.Elsewhere.IsOpen);
        Assert.Equal(JobSearchRules.Prices, count.Prices);
        Assert.Empty(_postings.Counted);
        Assert.Empty(_empty.Rows);
    }

    [Fact]
    public async Task UC121_R10_a_spent_budget_gives_its_reopening_day_and_offers_nothing_elsewhere()
    {
        await _budgets.Save(ProviderBudget.Read(5m, 5m, Now.AddDays(8), Now), TestContext.Current.CancellationToken);
        _postings.Totals = _ => new OpenPostingsTotals(6, 0);

        var count = await Count(Query());

        Assert.Equal(new CountElsewhere(false, new DateOnly(2027, 1, 18), 0, 0), count.Elsewhere);
    }

    [Fact]
    public async Task UC121_R11_everywhere_searches_only_the_ready_countries_and_remote_offers()
    {
        await Count(Query(country: ""));

        var asked = _postings.Counted[0];
        Assert.Equal(["CM", "CA"], asked.Countries);
        Assert.True(asked.IsRemote);
    }

    [Fact]
    public async Task UC121_R4_nothing_found_offers_the_whole_country_and_a_longer_period_and_notes_the_search()
    {
        _postings.Totals = c => new OpenPostingsTotals(c.AllOf.Count == 0 ? 4 : c.From == new DateOnly(2026, 11, 11) ? 2 : 0, 0);

        var count = await Count(Query(town: "Kribi"));

        Assert.Equal((0, 4, 2), (count.Offers, count.WholeCountry, count.LongerPeriod));
        Assert.Empty(count.Prices);
        Assert.Equal((User, new EmptySearch("CM", "comptable", "kribi"), new DateOnly(2027, 1, 10)), Assert.Single(_empty.Rows));
    }

    [Fact]
    public async Task UC122_R5_an_account_writes_ten_empty_searches_a_day_at_most()
    {
        for (var n = 0; n < 15; n++)
        {
            await Count(Query(job: $"Métier {(char)('a' + n)}"));
        }

        Assert.Equal(10, _empty.Rows.Count);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("Comptable", "http://exemple.test/a?b=1234567")]
    public async Task UC096_R12_a_job_or_a_town_that_cannot_be_searched_is_refused(string job, string town) =>
        await Assert.ThrowsAsync<JobSearchInvalid>(() => Count(Query(job, town)));

    [Fact]
    public async Task UC121_R13_zero_because_already_obtained_gives_the_search_that_holds_them()
    {
        var earlier = JobSearch.Obtain(Guid.CreateVersion7(), User, Query() with { Offers = 3 }, Now);
        await _searches.Add(earlier, TestContext.Current.CancellationToken);
        await _searches.AddResults(
            earlier, [new JobSearchResult(Guid.CreateVersion7(), AnOffer.Posting(), null)], TestContext.Current.CancellationToken);

        Assert.Equal(earlier.Id, (await Count(Query("  COMPTABLE "))).PreviousSearchId);
        Assert.Null((await Count(Query(town: "Douala"))).PreviousSearchId);

        _postings.Totals = _ => new OpenPostingsTotals(2, 0);
        Assert.Null((await Count(Query())).PreviousSearchId);
    }
}