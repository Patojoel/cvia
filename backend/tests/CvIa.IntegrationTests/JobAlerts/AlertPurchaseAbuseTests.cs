#pragma warning disable EF1002, EF1003, CA1861, CA2100, CA1515, CA1305
using System.Net;

using CvIa.Domain.JobSearches;
using CvIa.IntegrationTests.Infrastructure;

namespace CvIa.IntegrationTests.JobAlerts;

/// <summary>UC-121 A3 : acheter les autres offres d'une alerte, jamais deux fois la même ni au mauvais prix.</summary>
public sealed class AlertPurchaseAbuseTests(PostgresFixture postgres) : AlertAbuseBase(postgres)
{
    private static object Buy(Guid id, int offers) => new { id, offers };

    private async Task Coherent(Guid userId, int before, int free)
    {
        var given = await Text($"SELECT coalesce(string_agg(n::text, ',' ORDER BY n), '') FROM (SELECT count(*) AS n FROM job_search_results WHERE user_id = '{userId}' GROUP BY search_id) s");
        var prices = given.Split(',', StringSplitOptions.RemoveEmptyEntries).Sum(n => JobSearchRules.PriceOf(int.Parse(n)));
        var balance = await Number($"SELECT available::int FROM credit_balances WHERE user_id = '{userId}'");
        var results = await Number($"SELECT count(*)::int FROM job_search_results WHERE user_id = '{userId}'");
        var distinct = await Number($"SELECT count(DISTINCT posting->>'company')::int FROM job_search_results WHERE user_id = '{userId}'");
        Assert.Equal(prices, before - balance);
        Assert.Equal(results, distinct);
        Assert.Equal(results + free, await Obtained(userId));
    }

    [Fact]
    public async Task Alerts_and_the_ordinary_search_bought_together_never_sell_twice()
    {
        var access = await Candidate(credits: 100);
        var userId = await Api.UserId(access);
        await Many(23);
        List<Guid> alerts = [await Save(access, Alert()), await Save(access, Alert(town: "")), await Save(access, Alert(job: "Aide-comptable"))];
        await Round();
        var answers = await Task.WhenAll(
            alerts.Select((id, n) => Api.Send(access, HttpMethod.Post, $"{Alerts}/{id}/searches", Buy(Guid.CreateVersion7(), 7), $"alerte-{n}"))
                .Append(Api.Send(access, HttpMethod.Post, $"{Alerts}/{alerts[0]}/searches", Buy(Guid.CreateVersion7(), 7), "alerte-bis"))
                .Append(Api.Send(access, HttpMethod.Post, Searches, Ask(Guid.CreateVersion7()), "recherche")));
        await Coherent(userId, 100, free: 3);
    }

    [Fact]
    public async Task The_same_request_sent_ten_times_together_is_paid_once()
    {
        var access = await Candidate(credits: 100);
        var userId = await Api.UserId(access);
        await Many(23);
        var alert = await Save(access, Alert());
        await Round();
        var id = Guid.CreateVersion7();
        var answers = await Task.WhenAll(Enumerable.Range(0, 10).Select(n =>
            Api.Send(access, HttpMethod.Post, $"{Alerts}/{alert}/searches", Buy(id, 6), n % 2 == 0 ? "cle" : $"cle-{n}")));
        Assert.Equal(97, await Api.Balance(access));
        await Coherent(userId, 100, free: 3);
    }

    [Fact]
    public async Task Ids_and_keys_of_others_and_replays_after_the_alert_is_gone()
    {
        var victim = await Candidate(credits: 20);
        var thief = await Candidate("677777777", credits: 20);
        var thiefId = await Api.UserId(thief);
        await Many(12);
        var theirs = await Save(victim, Alert());
        var mine = await Save(thief, Alert());
        await Round();
        var search = Guid.CreateVersion7();
        await Api.Expect(HttpStatusCode.Created, victim, HttpMethod.Post, $"{Alerts}/{theirs}/searches", Buy(search, 4), "cle");

        using var sameId = await Api.Send(thief, HttpMethod.Post, $"{Alerts}/{mine}/searches", Buy(search, 4), "cle");
        using var theirAlert = await Api.Send(thief, HttpMethod.Post, $"{Alerts}/{theirs}/searches", Buy(search, 4), "cle");
        using var theirSearch = await Api.Send(thief, HttpMethod.Get, $"{Searches}/{search}");
        Assert.Equal((HttpStatusCode.Conflict, HttpStatusCode.NotFound, HttpStatusCode.NotFound), (sameId.StatusCode, theirAlert.StatusCode, theirSearch.StatusCode));
        Assert.Equal((20, 3), (await Api.Balance(thief), await Obtained(thiefId)));

        // Son propre rejeu : même clé, autre recherche ; puis l'alerte modifiée ou supprimée.
        var own = Guid.CreateVersion7();
        await Api.Expect(HttpStatusCode.Created, thief, HttpMethod.Post, $"{Alerts}/{mine}/searches", Buy(own, 4), "k1");
        await Api.Refused(HttpStatusCode.Conflict, "IDEMPOTENCY_KEY_REUSED", thief, HttpMethod.Post, $"{Alerts}/{mine}/searches", Buy(Guid.CreateVersion7(), 4), "k1");
        await Api.Refused(HttpStatusCode.Conflict, "IDEMPOTENCY_KEY_REUSED", thief, HttpMethod.Post, $"{Alerts}/{mine}/searches", Buy(own, 5), "k1");
        await Api.Expect(HttpStatusCode.NoContent, thief, HttpMethod.Delete, $"{Alerts}/{mine}");
        await Api.Expect(HttpStatusCode.NotFound, thief, HttpMethod.Post, $"{Alerts}/{mine}/searches", Buy(own, 4), "k1");
        Assert.Equal(18, await Api.Balance(thief));
    }

    [Fact]
    public async Task The_day_and_month_limits_hold_on_this_route()
    {
        var access = await Candidate(credits: 500);
        var userId = await Api.UserId(access);
        await Many(40);
        var alert = await Save(access, Alert());
        await Round();
        var statuses = new List<string>();
        for (var n = 0; n < 12; n++)
        {
            using var answer = await Api.Send(access, HttpMethod.Post, $"{Alerts}/{alert}/searches", Buy(Guid.CreateVersion7(), 1), $"jour-{n}");
            statuses.Add(answer.StatusCode == HttpStatusCode.Created ? "201" : (await CandidateApi.Body(answer)).GetProperty("code").GetString()!);
        }

        Assert.Equal(10, statuses.Count(s => s == "201"));

        // 296 offres dans le mois : il en reste 4, à leur prix.
        await Api.Sql("UPDATE job_searches SET requested_at = requested_at - interval '2 days'");
        await Api.Sql($"""
            INSERT INTO job_search_results (id, user_id, search_id, position, posting, level, reason)
            SELECT gen_random_uuid(), '{userId}', (SELECT id FROM job_searches LIMIT 1), 100 + n,
                   jsonb_build_object('title', 'A', 'company', '', 'location', '', 'text', '', 'url', 'https://a.test/', 'source', ''), NULL, ''
            FROM generate_series(1, 286) n
            """);
        var before = await Api.Balance(access);
        var last = await Api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, $"{Alerts}/{alert}/searches", Buy(Guid.CreateVersion7(), 20), "mois");
        Assert.Equal((4, 2), (last.GetProperty("offers").GetArrayLength(), before - await Api.Balance(access)));
        await Api.Refused(HttpStatusCode.UnprocessableEntity, "JOB_SEARCH_MONTHLY_LIMIT", access, HttpMethod.Post, $"{Alerts}/{alert}/searches", Buy(Guid.CreateVersion7(), 1), "trop");
    }

    [Fact]
    public async Task Buying_while_the_assistant_ranks_neither_loses_nor_doubles_an_offer()
    {
        var access = await Candidate(credits: 100);
        var userId = await Api.UserId(access);
        await Many(14);
        var alert = await Save(access, Alert());
        Ranker.BeforeRank = async call =>
        {
            if (call == 1)
            {
                using var refused = await Api.Send(access, HttpMethod.Post, $"{Alerts}/{alert}/searches", Buy(Guid.CreateVersion7(), 5), "pendant");
                Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
                await Api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Searches, Ask(Guid.CreateVersion7()), "ordinaire");
            }
        };
        await Round();
        await Coherent(userId, 100, free: 3);
        Assert.Equal((1, 1), Total(await Api.Read(access, Alerts)));
    }

    [Fact]
    public async Task A_page_already_sold_by_the_provider_is_neither_counted_nor_sold_nor_given()
    {
        var access = await Candidate(credits: 100);
        var userId = await Api.UserId(access);
        Provider.Give(Found("Comptable", "SAWA Finance SARL", "Douala", "https://emploi.exemple.test/1"));
        await Api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, Searches, Ask(Guid.CreateVersion7(), isElsewhere: true), "ailleurs");
        await Api.RunJobs();
        Assert.Equal(1, await Number($"SELECT count(*)::int FROM job_search_results WHERE user_id = '{userId}'"));
        await Posting("Aide-comptable", "Sawa", url: "https://emploi.exemple.test/1");
        await Save(access, Alert());
        await Round();
        Assert.Empty(Offers(await Api.Read(access, Alerts)));
        Assert.Equal((0, 0), Total(await Api.Read(access, Alerts)));
    }
}