using System.Globalization;
using System.Net;
using System.Text.Json;

using CvIa.Api.Shared.Operator;
using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-122 en E2E : ce qui est à traiter, et le mois de la recherche.</summary>
public sealed class AdminJobSearchMonthTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Root = "/api/v1/admin/job-catalog";
    private const string Month = $"{Root}/months/2026-11";
    private const string Tonight = "((now() AT TIME ZONE 'Africa/Douala') - interval '5 hours')::date";

    private static readonly Guid Aline = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1");
    private static readonly Guid Brice = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c2");
    private static readonly Guid Chantal = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c3");

    private AdminApi _api = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        // Sans lecture du budget en tâche de fond : le test écrit la sienne.
        _api = await AdminApi.Start(postgres, services => services.AddSingleton<IProviderUsage>(new SilentProvider()));
        await _api.AddUser(Aline, "+237699000001");
        await _api.AddUser(Brice, "+237699000002");
        await _api.AddUser(Chantal, "+237699000003");
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC122_R1_a_candidate_finds_nothing_and_a_visitor_is_asked_to_sign_in()
    {
        var candidate = await _api.Get(Month, Aline);
        var visitor = await _api.Get(Month, Guid.Empty);

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.Unauthorized), (candidate.Status, visitor.Status));
    }

    [Theory]
    [InlineData("2026-13")]
    [InlineData("2026-1")]
    [InlineData("11-2026")]
    [InlineData("0001-01")]
    [InlineData("2099-01")]
    public async Task UC122_a_month_badly_written_or_to_come_is_refused(string month)
    {
        var (status, _) = await _api.Get($"{Root}/months/{month}");

        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Fact]
    public async Task UC122_a_month_without_anything_is_all_zeros_and_a_past_month_says_nothing_of_Apify()
    {
        await _api.Execute("""
            INSERT INTO provider_budgets (provider, limit_usd_micros, used_usd_micros, renews_at, read_at)
            VALUES ('apify', 5000000, 1200000, now() + interval '10 days', now() - interval '3 days')
            """);

        var (status, past) = await _api.Get(Month);
        var current = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(1)).ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var (_, now) = await _api.Get($"{Root}/months/{current}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(
            """{"month":"2026-11","searches":{"total":0,"ours":0,"oursThenElsewhere":0,"elsewhere":0,"empty":0},"ai":[],"apify":null,"credits":{"purchased":0,"offered":0},"withoutResult":[]}""",
            past.GetRawText());
        // R3 : Apify ne répond plus depuis trois jours : la dernière valeur connue, avec sa date.
        Assert.Equal(1.2m, now.GetProperty("apify").GetProperty("usedUsd").GetDecimal());
        Assert.NotEqual(JsonValueKind.Null, now.GetProperty("apify").GetProperty("readAt").ValueKind);
    }

    [Fact]
    public async Task UC122_the_month_is_the_one_of_the_service_time_zone_and_each_search_is_of_one_kind()
    {
        // Douala a une heure d'avance : novembre va du 31 octobre 23 h au 30 novembre 23 h, temps universel.
        await Search(Aline, "2026-10-31T23:00:00Z", results: 1);
        await Search(Aline, "2026-11-30T22:59:59Z", results: 1);
        await Search(Aline, "2026-10-31T22:59:59Z", results: 1);
        await Search(Aline, "2026-11-30T23:00:00Z", results: 1);
        await Search(Brice, "2026-11-10T10:00:00Z", results: 1, purpose: "complete", error: "NO_JOB_FOUND");
        await Search(Brice, "2026-11-11T10:00:00Z", results: 2, purpose: "elsewhere");
        await Search(Brice, "2026-11-12T10:00:00Z", results: 0, purpose: "elsewhere", isRunning: true);
        await Search(Chantal, "2026-11-13T10:00:00Z", results: 0, purpose: "elsewhere", error: "NO_JOB_FOUND");
        await Search(Chantal, "2026-11-14T10:00:00Z", results: 0, purpose: "elsewhere", error: "AI_UNAVAILABLE");

        var (_, body) = await _api.Get(Month);

        Assert.Equal("""{"total":7,"ours":2,"oursThenElsewhere":1,"elsewhere":2,"empty":2}""", body.GetProperty("searches").GetRawText());
    }

    [Fact]
    public async Task UC122_R3_each_use_of_the_AI_has_its_line_and_an_unknown_cost_is_said_unknown()
    {
        var trial = await Job(Brice, "source.trial", "2026-11-05T10:00:00Z");
        var night = Guid.CreateVersion7();
        await Call("posting.read", night, 100);
        await Call("posting.read", night, null);
        await Call("posting.read", trial, 30);
        await Call("trade.classify", night, null);
        await Call("cv.rank_offers", Guid.CreateVersion7(), 7);
        await Call("cv.rank_offers", null, 9);
        await Call("cv.rewrite", null, 5_000);

        var (_, body) = await _api.Get(Month);

        Assert.Equal(
            """[{"usage":"reading","calls":2,"costUsdMicros":100,"unknownCalls":1},{"usage":"trial","calls":1,"costUsdMicros":30,"unknownCalls":0},"""
            + """{"usage":"classify","calls":1,"costUsdMicros":null,"unknownCalls":1},{"usage":"search_ranking","calls":1,"costUsdMicros":7,"unknownCalls":0},"""
            + """{"usage":"alert_ranking","calls":1,"costUsdMicros":9,"unknownCalls":0}]""",
            body.GetProperty("ai").GetRawText());
    }

    [Fact]
    public async Task UC122_R4_bought_and_offered_credits_are_told_apart_and_the_returned_ones_do_not_count()
    {
        // Payée dans notre base avec les crédits de bienvenue : 5 offerts.
        await Paid(Aline, credits: 5, offered: 5);
        // Achat des « autres offres » d'une alerte, moitié offerts, moitié achetés : 2 et 3.
        await Paid(Aline, credits: 5, offered: 2);
        // Chez le fournisseur, 5 réservés dont 2 offerts, 4 rendus : 1 offert.
        await Paid(Brice, credits: 5, offered: 2, jobKind: "offers.search", refunded: 4);
        // 5 réservés dont 2 offerts, 1 rendu : 2 offerts et 2 achetés.
        await Paid(Brice, credits: 5, offered: 2, jobKind: "offers.search", refunded: 1);
        // Tout rendu, une autre tâche, un autre mois : rien.
        await Paid(Chantal, credits: 5, offered: 0, jobKind: "offers.search", outcome: "refunded", refunded: 5);
        await Paid(Chantal, credits: 4, offered: 0, jobKind: "cv.tailor");
        await Paid(Chantal, credits: 3, offered: 0, at: "2026-11-30T23:00:00Z");
        // Rendue plus tard par un administrateur : les achetés d'abord.
        await Paid(Chantal, credits: 6, offered: 2, returnedByAdmin: 5);

        var (_, body) = await _api.Get(Month);

        // Achetés : 0 + 3 + 0 + 2 + 0. Offerts : 5 + 2 + 1 + 2 + 1.
        Assert.Equal("""{"purchased":5,"offered":11}""", body.GetProperty("credits").GetRawText());
    }

    [Fact]
    public async Task UC122_R5_searches_without_result_come_from_both_journals_without_naming_anyone()
    {
        await Empty(Aline, "soudeur", "limbé", "2026-11-03");
        await Empty(Brice, "soudeur", "limbé", "2026-11-03");
        await Search(Chantal, "2026-11-03T10:00:00Z", 0, "elsewhere", "NO_JOB_FOUND", job: "Soudeur", town: "Limbé");
        // La même recherche du même compte le même jour, dans les deux journaux : une fois.
        await Search(Aline, "2026-11-03T11:00:00Z", 0, "elsewhere", "NO_JOB_FOUND", job: "soudeur", town: "limbé");
        await Empty(Aline, "jean dupont", "kribi", "2026-11-04");
        await Empty(Brice, "jean dupont", "kribi", "2026-11-04");
        await Search(Aline, "2026-11-05T10:00:00Z", 1, "complete", "NO_JOB_FOUND", job: "soudeur", town: "limbé");
        // Une panne du fournisseur n'est pas une recherche sans résultat.
        await Search(Brice, "2026-11-06T10:00:00Z", 0, "elsewhere", "AI_UNAVAILABLE", job: "maçon", town: "");
        await Empty(Aline, "soudeur", "limbé", "2026-12-01");

        var (_, body) = await _api.Get(Month);

        Assert.Equal(
            """[{"countryCode":"CM","job":"soudeur","town":"limbé","count":4},{"countryCode":"CM","job":null,"town":null,"count":2}]""",
            System.Text.RegularExpressions.Regex.Unescape(body.GetProperty("withoutResult").GetRawText()));
        var raw = body.GetRawText();
        Assert.DoesNotContain("dupont", raw, StringComparison.Ordinal);
        Assert.DoesNotContain("237699", raw, StringComparison.Ordinal);
        Assert.DoesNotContain("0000000000c", raw, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC122_R6_the_overview_lists_what_is_to_handle_most_urgent_first()
    {
        var broken = await Source("Alpha", "broken", requestedBy: null, at: "now()");
        var discarded = await Source("Bêta", "discarded", requestedBy: null, at: "now()");
        await Source("Gamma", "discarded", requestedBy: AdminApi.AdminId, at: "now()");
        await Source("Delta", "discarded", requestedBy: null, at: "'2026-01-01'");
        var cut = await Source("Epsilon", "active", requestedBy: AdminApi.AdminId, at: "'2026-01-01'");
        await Reading(cut, "cut", "pages_refused", isListed: false);
        await Reading(discarded, "refused", "blocked", isListed: false);
        await _api.Execute($"""
            UPDATE prepared_countries SET ready_since = now() WHERE country_code = 'CM';
            INSERT INTO provider_budgets (provider, limit_usd_micros, used_usd_micros, renews_at, read_at)
            VALUES ('apify', 5000000, 4500000, now() + interval '10 days', now());
            """);

        var (status, body) = await _api.Get($"{Root}/overview");

        Assert.Equal(HttpStatusCode.OK, status);
        var todo = body.GetProperty("todo").EnumerateArray()
            .Select(item => string.Join('|', Text(item, "kind"), Text(item, "countryCode"), Text(item, "sourceName"), Text(item, "reason")))
            .ToList();
        Assert.Equal(
            ["source_broken|CM|Alpha|", "source_broken|CM|Epsilon|pages_refused", "source_discarded|CM|Bêta|blocked",
             "country_below|CM||", "apify_low|||", "no_reading|||"],
            todo);
        Assert.Equal(broken, body.GetProperty("todo")[0].GetProperty("sourceId").GetGuid());

        await Reading(broken, "done", null, isListed: true);
        var (_, after) = await _api.Get($"{Root}/overview");
        Assert.DoesNotContain("no_reading", after.GetProperty("todo").GetRawText(), StringComparison.Ordinal);
        Assert.NotEqual(JsonValueKind.Null, after.GetProperty("todo")[0].GetProperty("lastReadOn").ValueKind);
    }

    [Fact]
    public async Task UC121_the_demonstration_leaves_Cameroon_ready_and_Canada_not_and_every_block_says_something()
    {
        using var output = new StringWriter();
        Assert.Equal(0, await OperatorCommands.Run(_api.Factory.Services, ["catalog", "seed-demo"], output, Ct));
        var first = await Demo();
        Assert.Equal(0, await OperatorCommands.Run(_api.Factory.Services, ["catalog", "seed-demo"], output, Ct));

        Assert.Equal(first, await Demo());
        var (_, overview) = await _api.Get($"{Root}/overview");
        Assert.Contains("country_below", overview.GetProperty("todo").GetRawText(), StringComparison.Ordinal);
        Assert.Equal(8L, await _api.Scalar<long>("SELECT count(*) FROM job_sources"));
        Assert.Equal(130L, await _api.Scalar<long>("SELECT count(*) FROM job_postings"));
        var current = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(1)).ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var (_, month) = await _api.Get($"{Root}/months/{current}");
        Assert.Equal(
            ["reading", "classify", "search_ranking", "alert_ranking"],
            month.GetProperty("ai").EnumerateArray().Select(line => line.GetProperty("usage").GetString()).Where(usage => usage != "trial"));
        Assert.Equal(1, month.GetProperty("ai")[0].GetProperty("unknownCalls").GetInt32());
        Assert.NotEqual(0, month.GetProperty("withoutResult").GetArrayLength());
    }

    // Bornée : une attente sans fin échoue au lieu de bloquer la suite (le jeton du test est annulé).
    [Fact(Timeout = 180_000)]
    public async Task UC122_the_demonstration_of_an_account_with_a_CV_and_credits_buys_one_search()
    {
        var token = TestContext.Current.CancellationToken;
        // La vraie horloge : figée, deux étapes d'une source auraient la même date et des ids dans le désordre.
        await using var api = await CandidateApi.Start(postgres, DateTimeOffset.UtcNow, services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton(TimeProvider.System);
        });
        var access = await api.SignUpWithGlobalCv();
        var userId = await api.UserId(access);
        await api.Sql($"UPDATE credit_balances SET available = 10, offered = 4 WHERE user_id = '{userId}'");
        using var output = new StringWriter();
        Assert.Equal(0, await OperatorCommands.Run(api.Factory.Services, ["admin", "grant-role", "--user", userId.ToString()], output, token));

        Assert.Equal(0, await OperatorCommands.Run(api.Factory.Services, ["catalog", "seed-demo"], output, token));
        Assert.Equal(0, await OperatorCommands.Run(api.Factory.Services, ["catalog", "seed-demo"], output, token));

        var reader = await api.Db(db => db.Database.SqlQuery<string>($"""
            SELECT concat_ws(' ', (SELECT count(*) FROM job_searches), (SELECT count(*) FROM job_search_results),
                (SELECT count(*) FROM credit_reservations), (SELECT count(*) FROM job_alerts)) AS "Value"
            """).SingleAsync(token));
        Assert.Equal("1 3 1 1", reader);
    }

    // Ce que voit un candidat : (prêt, des offres) au Cameroun puis au Canada, et les appels à l'IA inscrits.
    private async Task<(bool, bool, bool, long)> Demo()
    {
        var cameroon = await Count("CM");
        var canada = await Count("CA");
        return (cameroon.GetProperty("isReady").GetBoolean(), cameroon.GetProperty("offers").GetInt32() > 0,
            canada.GetProperty("isReady").GetBoolean(), await _api.Scalar<long>("SELECT count(*) FROM ai_calls"))
            is var seen && seen is (true, true, false, > 0) ? seen : throw new InvalidOperationException($"Démonstration : {seen}");
    }

    private async Task<JsonElement> Count(string country)
    {
        var (status, body) = await _api.Post(
            "/api/v1/me/job-searches/count",
            $$"""{"job":"Comptable","town":"","countryCode":"{{country}}","isRemote":false}""", asUser: Aline);
        Assert.Equal(HttpStatusCode.OK, status);
        return body;
    }

    private sealed class SilentProvider : IProviderUsage
    {
        public ProviderAllowance? Allowance => ProviderAllowance.Of(5m, 0.15m);

        public Task<ProviderUsage?> Read(CancellationToken cancellationToken) => Task.FromResult<ProviderUsage?>(null);
    }

    private static string Text(JsonElement item, string name) => item.GetProperty(name).GetString() ?? "";

    private async Task<Guid> Job(Guid user, string kind, string at)
    {
        var id = Guid.CreateVersion7();
        await _api.Execute($"INSERT INTO ai_jobs (id, user_id, kind, idempotency_key, requested_at) VALUES ('{id}', '{user}', '{kind}', '{id}', '{at}')");
        return id;
    }

    private async Task Search(
        Guid user, string at, int results, string? purpose = null, string? error = null, bool isRunning = false, string job = "comptable",
        string town = "douala")
    {
        var id = Guid.CreateVersion7();
        var query = JsonSerializer.Serialize(new { job, town, countryCode = "CM" });
        await _api.Execute($"INSERT INTO job_searches (id, user_id, query, query_hash, requested_at) VALUES ('{id}', '{user}', '{query}', 'h', '{at}')");
        for (var n = 0; n < results; n++)
        {
            await _api.Execute(
                $"INSERT INTO job_search_results (id, user_id, search_id, position, posting, reason) VALUES ('{Guid.CreateVersion7()}', '{user}', '{id}', {n}, '{{}}', '')");
        }

        if (purpose is null)
        {
            return;
        }

        var task = await Job(user, "offers.search", at);
        await _api.Execute(
            $"INSERT INTO job_search_tasks (job_id, user_id, search_id, purpose, requested_at) VALUES ('{task}', '{user}', '{id}', '{purpose}', '{at}')");
        if (!isRunning)
        {
            var (outcome, code) = error is null ? ("succeeded", "NULL") : ("failed", $"'{error}'");
            await _api.Execute(
                $"INSERT INTO ai_job_completed_steps (job_id, user_id, outcome, error_code, completed_at) VALUES ('{task}', '{user}', '{outcome}', {code}, '{at}')");
        }
    }

    private Task Call(string action, Guid? job, int? cost)
    {
        var id = Guid.CreateVersion7();
        return _api.Execute($"""
            INSERT INTO ai_calls (id, job_id, action, called_at) VALUES ('{id}', {(job is null ? "NULL" : $"'{job}'")}, '{action}', '2026-11-05T10:00:00Z');
            INSERT INTO ai_call_results (call_id, model, prompt_version, outcome, cost_usd_micros)
            VALUES ('{id}', 'm', 'v', 'succeeded', {cost?.ToString(CultureInfo.InvariantCulture) ?? "NULL"});
            """);
    }

    private async Task Paid(
        Guid user, int credits, int offered, string? jobKind = null, string outcome = "debited", int refunded = 0,
        string at = "2026-11-08T10:00:00Z", int returnedByAdmin = 0)
    {
        var reservation = Guid.CreateVersion7();
        // Sans tâche : un achat dans notre base, dont la cause est la recherche.
        var source = jobKind is null ? Guid.CreateVersion7() : await Job(user, jobKind, at);
        await _api.Execute($"""
            INSERT INTO credit_reservations (id, user_id, source_id, credits, offered_credits, reserved_at)
            VALUES ('{reservation}', '{user}', '{source}', {credits}, {offered}, '{at}');
            INSERT INTO credit_reservation_completed_steps (reservation_id, user_id, outcome, completed_at)
            VALUES ('{reservation}', '{user}', '{outcome}', '{at}');
            """);
        foreach (var (kind, amount, cause) in new[] { ("refund", refunded, reservation), ("adjustment", returnedByAdmin, source) })
        {
            if (amount > 0)
            {
                await _api.Execute(
                    $"INSERT INTO credit_entries (id, user_id, kind, amount, source_id, created_at) VALUES ('{Guid.CreateVersion7()}', '{user}', '{kind}', {amount}, '{cause}', '{at}')");
            }
        }
    }

    private Task Empty(Guid user, string job, string town, string day) => _api.Execute(
        $"INSERT INTO empty_searches (id, user_id, country_code, job, town, searched_on) VALUES ('{Guid.CreateVersion7()}', '{user}', 'CM', '{job}', '{town}', '{day}')");

    private async Task<Guid> Source(string name, string step, Guid? requestedBy, string at)
    {
        var id = Guid.CreateVersion7();
        var state = Guid.CreateVersion7();
        await _api.Execute($"""
            INSERT INTO job_sources (id, country_code, name, category, site_url, site_key, version)
            VALUES ('{id}', 'CM', '{name}', '', 'https://{id}.test', '{id}', 1);
            INSERT INTO job_source_accesses (source_id, revision) VALUES ('{id}', 1);
            INSERT INTO job_source_states (id, source_id, step, reason, requested_by, requested_at)
            VALUES ('{state}', '{id}', '{step}', {(step == "discarded" ? "'Refus.'" : "NULL")},
                    {(requestedBy is null ? "NULL" : $"'{requestedBy}'")}, {at});
            INSERT INTO job_source_completed_steps (state_id, source_id, step, outcome, completed_at)
            VALUES ('{state}', '{id}', '{step}', 'confirmed', {at});
            """);
        return id;
    }

    private Task Reading(Guid source, string outcome, string? reason, bool isListed)
    {
        var id = Guid.CreateVersion7();
        var listed = isListed ? $"INSERT INTO source_reading_counts (reading_id, kind, number) VALUES ('{id}', 'listed', 1);" : "";
        return _api.Execute($"""
            INSERT INTO source_readings (id, source_id, night, requested_at) VALUES ('{id}', '{source}', {Tonight}, now());
            INSERT INTO source_reading_completed_steps (reading_id, outcome, reason, completed_at)
            VALUES ('{id}', '{outcome}', {(reason is null ? "NULL" : $"'{reason}'")}, now());
            {listed}
            """);
    }
}