using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.JobCatalog.Queries.GetJobCatalogOverview;
using CvIa.Domain.JobSearches;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-122 R5 et R6 : les recherches sans résultat et ce qui est à traiter.</summary>
public sealed class JobCatalogReportTests
{
    private static readonly Guid Aline = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");
    private static readonly Guid Brice = Guid.Parse("0193d5a0-0000-7000-8000-000000000002");
    private static readonly Guid Chantal = Guid.Parse("0193d5a0-0000-7000-8000-000000000003");

    private static SearchWithoutResult Searched(Guid user, string job, string town, int day = 4, string country = "CM") =>
        new(user, country, job, town, new DateOnly(2027, 1, day));

    [Fact]
    public void UC122_R5_a_town_written_by_two_accounts_is_among_the_others_and_named_at_three()
    {
        var two = WithoutResult.Summarize(
            [Searched(Aline, "soudeur", "limbé"), Searched(Aline, "soudeur", "limbé", day: 5), Searched(Brice, "soudeur", "limbé"),
             Searched(Chantal, "soudeur", "")]);
        var three = WithoutResult.Summarize(
            [Searched(Aline, "soudeur", "limbé"), Searched(Brice, "soudeur", "limbé"), Searched(Chantal, "soudeur", "limbé")]);

        Assert.Equal([new("CM", "soudeur", null, 3), new("CM", "soudeur", "", 1)], two);
        Assert.Equal([new("CM", "soudeur", "limbé", 3)], three);
    }

    [Fact]
    public void UC122_R5_the_job_and_the_town_are_each_judged_on_their_own()
    {
        var lines = WithoutResult.Summarize(
            [Searched(Aline, "jean dupont", "kribi"), Searched(Brice, "soudeur", "kribi"), Searched(Chantal, "soudeur", "kribi"),
             Searched(Aline, "soudeur", "chez jean")]);

        Assert.Equal([new("CM", "soudeur", "kribi", 2), new("CM", null, "kribi", 1), new("CM", "soudeur", null, 1)], lines);
        Assert.DoesNotContain(lines, line => line.Job == "jean dupont" || line.Town == "chez jean");
    }

    [Fact]
    public void UC122_R5_the_two_journals_count_the_same_search_of_the_same_day_once_however_it_was_written()
    {
        var lines = WithoutResult.Summarize(
            [Searched(Aline, "soudeur", "limbé"), Searched(Aline, "  Soudeur ", "Limbé"), Searched(Brice, "SOUDEUR", "limbé"),
             Searched(Chantal, "soudeur", "limbé")]);

        Assert.Equal([new("CM", "soudeur", "limbé", 3)], lines);
    }

    [Fact]
    public void UC122_R5_accounts_of_another_country_do_not_name_a_job_and_everywhere_has_no_line()
    {
        var lines = WithoutResult.Summarize(
            [Searched(Aline, "soudeur", ""), Searched(Brice, "soudeur", ""), Searched(Chantal, "soudeur", "", country: "CA"),
             Searched(Aline, "soudeur", "", country: "")]);

        Assert.Equal([new("CM", null, "", 2), new("CA", null, "", 1)], lines);
    }

    [Fact]
    public void UC122_R5_only_the_fifty_most_frequent_lines_are_kept()
    {
        var searches = Enumerable.Range(1, 60)
            .SelectMany(n => new[] { Aline, Brice, Chantal }.Select(user => Searched(user, $"métier {n:D2}", "")))
            .Append(Searched(Aline, "métier 60", "", day: 9));

        var lines = WithoutResult.Summarize(searches);

        Assert.Equal(50, lines.Count);
        Assert.Equal(new WithoutResult("CM", "métier 60", "", 4), lines[0]);
    }

    private static readonly JobCatalogLimits Limits = new(TimeSpan.FromMinutes(3), 100, 5, 100, 300, "Africa/Douala");

    private static PreparedCountryReadModel Country(string code, bool isReady, int active, int postings) => new(
        code, 1, isReady ? DateTimeOffset.UnixEpoch : null, new JobSourceStepCountsReadModel(0, active, 0, 0, 0), postings, 0, null);

    private static ApifyBudgetReadModel Apify(decimal remaining) =>
        new(5, 5 - remaining, remaining, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);

    [Fact]
    public void UC122_R6_what_is_to_handle_comes_most_urgent_first()
    {
        var todo = JobCatalogTodo.Of(
            [new(JobCatalogTodo.SourceDiscarded, "CM", Guid.Empty, "B"), new(JobCatalogTodo.SourceBroken, "CM", Guid.Empty, "A")],
            [Country("CM", isReady: true, active: 4, postings: 500)],
            Limits, isAiCapReached: true, Apify(0.99m), isNightWithoutReading: true);

        Assert.Equal(
            ["source_broken", "source_discarded", "country_below", "ai_cap_reached", "apify_low", "no_reading"],
            todo.Select(item => item.Kind));
        Assert.Equal(new JobCatalogTodoReadModel(JobCatalogTodo.CountryBelow, "CM"), todo[2]);
    }

    [Fact]
    public void UC122_R6_only_a_ready_country_under_a_threshold_and_less_than_one_dollar_are_to_handle()
    {
        var todo = JobCatalogTodo.Of(
            [],
            [Country("CM", isReady: true, active: 5, postings: 99), Country("CA", isReady: true, active: 5, postings: 100),
             Country("CI", isReady: false, active: 1, postings: 3)],
            Limits, isAiCapReached: false, Apify(1m), isNightWithoutReading: false);

        Assert.Equal("CM", Assert.Single(todo).CountryCode);
    }

    [Fact]
    public void UC122_R6_nothing_to_handle_is_an_empty_list_even_with_an_unknown_budget() =>
        Assert.Empty(JobCatalogTodo.Of([], [], Limits, isAiCapReached: false, apify: null, isNightWithoutReading: false));
}