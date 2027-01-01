#pragma warning disable EF1002, EF1003, CA1861, CA2100, CA1515, CA1305
using System.Net;
using System.Text.Json;

using CvIa.Domain.JobSearches;
using CvIa.IntegrationTests.Infrastructure;

namespace CvIa.IntegrationTests.JobAlerts;

/// <summary>UC-121 R12 : une offre ne se vend qu'une fois, et le fournisseur ne se paie qu'une fois.</summary>
public sealed class ProviderPaidOnceTests(PostgresFixture postgres) : AlertAbuseBase(postgres)
{
    private async Task<(string Access, Guid Id)> Asked(int credits = 5)
    {
        var access = await Candidate(credits: credits);
        var id = Guid.CreateVersion7();
        await Api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, Searches, Ask(id, isElsewhere: true), "ailleurs");
        return (access, id);
    }

    private Task<string> Ended() => Text("SELECT coalesce(string_agg(outcome || ' ' || coalesce(error_code, ''), ', '), 'en cours') FROM ai_job_completed_steps");

    private static bool IsSave(string sql) => sql.Contains("job_search_results", StringComparison.Ordinal) && sql.Contains("INSERT", StringComparison.Ordinal);

    [Fact]
    public async Task A_save_that_times_out_never_calls_the_provider_again()
    {
        var (access, _) = await Asked();
        Provider.Give(Found("Comptable", "Ailleurs", "Douala", "https://ailleurs.exemple.test/1"));
        // Ce que lève SaveAndCommit quand la base met plus de 30 secondes à écrire.
        Hook.On = sql => IsSave(sql) ? new TaskCanceledException() : null;
        for (var n = 0; n < 4; n++)
        {
            await Api.RunJobs();
        }

        Assert.Equal(1, Provider.Calls);
    }

    [Fact]
    public async Task A_save_that_always_fails_ends_the_search_and_gives_the_credits_back()
    {
        var (access, id) = await Asked();
        Provider.Give(Found("Comptable", "Ailleurs", "Douala", "https://ailleurs.exemple.test/1"));
        Hook.On = sql => IsSave(sql) ? new InvalidOperationException("panne") : null;
        await Api.RunJobs();
        Hook.On = null;
        await Api.RunJobs();
        var search = await Api.Read(access, $"{Searches}/{id}");
        Assert.Equal((1, 5, "failed"), (Provider.Calls, await Api.Balance(access), search.GetProperty("status").GetString()));
        Assert.Equal(0, await Number("SELECT count(*)::int FROM credit_reservations r WHERE NOT EXISTS (SELECT 1 FROM credit_reservation_completed_steps s WHERE s.reservation_id = r.id)"));
    }

    [Fact]
    public async Task One_hiccup_of_the_base_before_the_job_starts_is_tried_again()
    {
        var (access, _) = await Asked();
        Provider.Give(Found("Comptable", "Ailleurs", "Douala", "https://ailleurs.exemple.test/1"));
        var thrown = false;
        Hook.On = sql =>
        {
            if (thrown || !sql.Contains("FROM ai_jobs AS", StringComparison.Ordinal))
            {
                return null;
            }

            thrown = true;
            return new InvalidOperationException("connexion perdue");
        };
        await Api.RunJobs();
        await Api.RunJobs();
        Assert.True(thrown);
        Assert.Equal(1, Provider.Calls);
    }

    [Fact]
    public async Task An_offer_of_the_provider_without_its_town_is_not_sold_again_by_our_base()
    {
        var (access, _) = await Asked(credits: 20);
        var userId = await Api.UserId(access);
        Provider.Give(Found("Comptable", "Sotraco", "Cameroun", "https://agregateur.exemple.test/1"));
        await Api.RunJobs();
        Assert.Equal(1, await Number($"SELECT count(*)::int FROM job_search_results WHERE user_id = '{userId}'"));
        await Posting("Comptable", "Sotraco", "Douala", url: "https://sotraco.exemple.test/emploi");
        var count = await Api.Expect(HttpStatusCode.OK, access, HttpMethod.Post, $"{Searches}/count", new { job = "Comptable", town = "", countryCode = "CM", isRemote = false });
        using var bought = await Api.Send(access, HttpMethod.Post, Searches, Ask(Guid.CreateVersion7()), "base");
        Assert.Equal(1, await Number($"SELECT count(*)::int FROM job_search_results WHERE user_id = '{userId}'"));
    }

    [Theory]
    [InlineData("Cameroun", "Douala")]
    [InlineData("Douala", "Cameroun")]
    public async Task The_same_offer_in_two_searches_with_and_without_its_town(string first, string second)
    {
        var (access, _) = await Asked(credits: 20);
        var userId = await Api.UserId(access);
        Provider.Give(Found("Comptable", "Sotraco", first, "https://un.exemple.test/1"));
        await Api.RunJobs();
        Provider.Give(Found("Comptable", "Sotraco", second, "https://deux.exemple.test/2"));
        await Api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, Searches, Ask(Guid.CreateVersion7(), isElsewhere: true, job: "Aide comptable"), "deux");
        await Api.RunJobs();
        var sold = await Number($"SELECT count(*)::int FROM job_search_results WHERE user_id = '{userId}'");
        Assert.Equal(1, sold);
    }

    [Fact]
    public async Task An_alert_neither_gives_nor_sells_an_offer_of_the_provider_without_its_town()
    {
        var (access, _) = await Asked(credits: 20);
        Provider.Give(Found("Aide-comptable", "Sotraco", "Cameroun", "https://un.exemple.test/1"));
        await Api.RunJobs();
        await Posting("Aide-comptable", "Sotraco", "Douala", url: "https://sotraco.exemple.test/emploi");
        await Save(access, Alert());
        await Round();
        var mine = await Api.Read(access, Alerts);
        Assert.Empty(Offers(mine));
    }

    [Fact]
    public async Task Honest_offers_of_the_provider_are_all_given()
    {
        var (access, id) = await Asked(credits: 5);
        Provider.Give(
            Found("Comptable", "Adecco", "Douala", "https://a.exemple.test/1"),
            Found("Comptable", "Adecco", "Yaoundé", "https://a.exemple.test/2"),
            Found("Comptable", "", "Douala", "https://a.exemple.test/3"),
            Found("Aide-comptable", "Adecco", "Douala", "https://a.exemple.test/4"));
        await Api.RunJobs();
        var search = await Api.Read(access, $"{Searches}/{id}");
        Assert.Equal((4, 3), (search.GetProperty("offers").GetArrayLength(), await Api.Balance(access)));
        Assert.Equal(JsonValueKind.Array, search.GetProperty("offers").ValueKind);
    }
}