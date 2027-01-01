using System.Net;
using System.Text.Json;

#pragma warning disable EF1002, EF1003, CA1861, CA2100
using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.JobSearches.Commands.SaveJobSearchResults;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Infrastructure.Ai.Jobs;
using CvIa.Infrastructure.JobApplications;
using CvIa.Infrastructure.JobSearches.Providers;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

public sealed class JobSearchElsewhereAbuseTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Url = "/api/v1/me/job-searches";
    private static readonly DateOnly Today = new(2026, 12, 25);

    private readonly Provider _provider = new();
    private readonly CapturedLogs _logs = new();
    private CandidateApi _api = null!;
    private string _connection = "";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static void Say(string line) => TestContext.Current.TestOutputHelper?.WriteLine(line);

    public async ValueTask InitializeAsync()
    {
        _api = await CandidateApi.Start(
            postgres, new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero),
            services =>
            {
                services.Replace(ServiceDescriptor.Singleton<ILoggerFactory>(_ => new LoggerFactory([_logs])));
                services.Replace(ServiceDescriptor.Singleton<IJobSearchProvider>(_provider));
            },
            settings: new Dictionary<string, string> { ["RateLimiting:JobSearchesPerUserPerHour"] = "1000" });
        await _api.Sql("""
            UPDATE prepared_countries SET ready_since = now() WHERE country_code IN ('CM', 'CA');
            INSERT INTO trades (code, name_fr, name_en) VALUES ('2411', 'Comptable', 'Accountant');
            INSERT INTO trade_names (name_key, trade_code, origin, created_at) VALUES ('comptable', '2411', 'seed', now());
            """);
        _connection = await _api.Db(db => Task.FromResult(db.Database.GetConnectionString()!));
        await RefreshBudget();
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    // ---------- 2. budget : appels payants répétés ----------

    [Theory]
    [InlineData(3_600)]
    [InlineData(8_500)]
    public async Task A2_a_busy_save_does_not_pay_the_provider_twice(int heldFor)
    {
        var (access, id) = await Bought(6);
        var userId = await _api.UserId(access);
        await using var other = new NpgsqlConnection(_connection);
        await other.OpenAsync(Ct);
        _provider.Give(Found(1), Found(2));
        // Le verrou du compte est pris dès que le fournisseur a répondu, un peu plus de 3 secondes : une autre demande du même compte.
        var held = Task.CompletedTask;
        _provider.OnFind = call =>
        {
            if (call == 1)
            {
                using var take = new NpgsqlCommand($"SELECT pg_advisory_lock(hashtextextended('job-search:{userId}', 0))", other);
                take.ExecuteNonQuery();
                held = Task.Run(async () =>
                {
                    await Task.Delay(heldFor);
                    await using var free = new NpgsqlCommand("SELECT pg_advisory_unlock_all()", other);
                    await free.ExecuteNonQueryAsync();
                });
            }
        };
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        await _api.RunJobs();
        await held;

        Say($"appels payés : {_provider.Calls} ; solde {await _api.Balance(access)} ; {await State(access, id)}");
        Say($"{await Counts(userId)} ; {await Errors()}");
        Assert.Equal(1, _provider.Calls);
    }

    [Fact]
    public async Task A2_an_account_does_not_loop_for_free_on_failed_searches()
    {
        var access = await Buyer(5);
        _provider.IsDown = true;
        var statuses = new List<string>();
        for (var n = 0; n < 12; n++)
        {
            using var answer = await _api.Send(access, HttpMethod.Post, Url, Ask(Guid.CreateVersion7(), job: $"Metier {(char)('a' + n)}bc", isElsewhere: true), $"cle-{n}");
            var body = await CandidateApi.Body(answer);
            statuses.Add(answer.StatusCode == HttpStatusCode.Accepted ? "202" : body.GetProperty("code").GetString()!);
            await _api.RunJobs();
        }

        Say($"{string.Join(' ', statuses)} ; appels {_provider.Calls} ; solde {await _api.Balance(access)}");
        Assert.Equal(5, await _api.Balance(access));
        Assert.True(_provider.Calls <= 2 * JobSearchRules.DailyEmptyLimit, $"{_provider.Calls} appels au fournisseur dans la journée pour 0 crédit");
    }

    [Fact]
    public async Task A2_results_all_already_obtained_count_as_empty()
    {
        var access = await Buyer(20);
        _provider.Give(Found(1));
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, Url, Ask(Guid.CreateVersion7(), job: "Premier", isElsewhere: true), "cle-x");
        await _api.RunJobs();
        var statuses = new List<string>();
        for (var n = 0; n < 5; n++)
        {
            // Même annonce, autre adresse à chaque fois.
            _provider.Give(Found(1) with { Links = [$"https://autre{n}.exemple.test/a"] });
            using var answer = await _api.Send(access, HttpMethod.Post, Url, Ask(Guid.CreateVersion7(), job: $"Metier {(char)('a' + n)}bc", isElsewhere: true), $"cle-{n}");
            statuses.Add(answer.StatusCode == HttpStatusCode.Accepted ? "202" : (await CandidateApi.Body(answer)).GetProperty("code").GetString()!);
            await _api.RunJobs();
        }

        Say($"{string.Join(' ', statuses)} ; appels {_provider.Calls} ; solde {await _api.Balance(access)}");
        Assert.Equal(["202", "202", "202", "JOB_SEARCH_EMPTY_LIMIT", "JOB_SEARCH_EMPTY_LIMIT"], statuses);
        Assert.Equal(19, await _api.Balance(access));
    }

    [Fact]
    public async Task A2_the_ten_empty_searches_of_the_month_hold_when_asked_together()
    {
        var access = await Buyer(50);
        _provider.Give();
        for (var n = 0; n < 9; n++)
        {
            await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, Url, Ask(Guid.CreateVersion7(), job: $"Metier {(char)('a' + n)}bc", isElsewhere: true), $"cle-{n}");
            await _api.RunJobs();
            await _api.Sql("UPDATE job_searches SET requested_at = requested_at - interval '2 days'; UPDATE job_search_tasks SET requested_at = requested_at - interval '2 days'; UPDATE ai_job_completed_steps SET completed_at = completed_at - interval '2 days'");
        }

        var together = await Task.WhenAll(Enumerable.Range(0, 5).Select(n =>
            _api.Send(access, HttpMethod.Post, Url, Ask(Guid.CreateVersion7(), job: $"Autre {(char)('a' + n)}bc", isElsewhere: true), $"ens-{n}")));
        await _api.RunJobs();
        await _api.RunJobs();
        Say($"{string.Join(' ', together.Select(t => (int)t.StatusCode))} ; appels {_provider.Calls}");
        Assert.Equal(10, _provider.Calls);
    }

    // ---------- 1. argent ----------

    [Theory]
    [InlineData(29, true)]
    [InlineData(31, false)]
    public async Task A1_an_old_search_is_not_completed_its_offers_would_soon_be_erased(int days, bool isPossible)
    {
        var (access, id) = await Bought(6);
        _provider.Give(Found(1), Found(2), Found(3), Found(4));
        await _api.Sql($"UPDATE job_searches SET requested_at = requested_at - interval '{days} days'");

        var shown = (await _api.Read(access, $"{Url}/{id}")).GetProperty("elsewhere");
        using var asked = await _api.Send(access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");

        Assert.Equal(isPossible ? 4 : 0, shown.GetProperty("offers").GetInt32());
        Assert.Equal(isPossible ? HttpStatusCode.Accepted : HttpStatusCode.Conflict, asked.StatusCode);
    }

    [Fact]
    public async Task A1_the_old_period_of_an_old_search_is_not_searched_again()
    {
        var access = await Buyer(20);
        await Posting("Comptable", "Sawa 1", "Douala", Today.AddDays(-59));
        var id = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(id, from: Today.AddDays(-60), to: Today.AddDays(-50)), "achat");
        await _api.RunJobs();
        // 55 jours passent : la recherche et sa période reculent d'autant.
        await _api.Sql($$$"""UPDATE job_searches SET requested_at = requested_at - interval '55 days', query = query || jsonb_build_object('from', '{{{Today.AddDays(-115):yyyy-MM-dd}}}', 'to', '{{{Today.AddDays(-105):yyyy-MM-dd}}}')""");
        _provider.Give(Found(1) with { PostedOn = Today.AddDays(-110) });
        using var asked = await _api.Send(access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        await _api.RunJobs();
        var search = await _api.Read(access, $"{Url}/{id}");
        var oldest = search.GetProperty("offers").EnumerateArray().Select(o => o.GetProperty("postedOn").GetString()).ToList();
        Say($"{(int)asked.StatusCode} ; aujourd'hui {_api.Time.GetUtcNow():yyyy-MM-dd} ; parues {string.Join(' ', oldest)} ; appels {_provider.Calls}");
        Assert.Equal(0, _provider.Calls);
    }

    [Fact]
    public async Task A1_a_search_purged_during_the_task_gives_the_credits_back()
    {
        var (access, id) = await Bought(6);
        _provider.Give(Found(1));
        _provider.OnFind = _ =>
        {
            _api.Sql("UPDATE job_searches SET requested_at = requested_at - interval '61 days'").GetAwaiter().GetResult();
            _api.Factory.Services.GetRequiredService<ExpiredContactsPurger>().RunOnce(Ct).GetAwaiter().GetResult();
        };
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        await _api.RunJobs();
        Say($"solde {await _api.Balance(access)} ; appels {_provider.Calls} ; {await Ledger()}");
        Assert.Equal(17, await _api.Balance(access));
        await Ends();
    }

    [Fact]
    public async Task A1_an_account_erased_during_the_task_leaves_nothing_behind()
    {
        var (access, id) = await Bought(6);
        var userId = await _api.UserId(access);
        _provider.Give(Found(1));
        _provider.OnFind = _ => _api.Sql($"DELETE FROM users WHERE id = '{userId}'").GetAwaiter().GetResult();
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        await _api.RunJobs();
        await _api.RunJobs();
        Say($"tâches {await Rows("ai_jobs")} résultats {await Rows("job_search_results")} obtenues {await Rows("obtained_postings")} appels {_provider.Calls}");
        Assert.Equal((0, 0, 0, 1), (await Rows("ai_jobs"), await Rows("job_search_results"), await Rows("obtained_postings"), _provider.Calls));
    }

    [Fact]
    public async Task A1_a_storm_of_demands_purchases_and_turns_stays_consistent()
    {
        var access = await Buyer(30);
        for (var n = 0; n < 30; n++)
        {
            await Posting("Comptable", $"Sawa {n}", "Douala");
        }

        var ids = Enumerable.Range(0, 5).Select(_ => Guid.CreateVersion7()).ToList();
        foreach (var (id, n) in ids.Select((id, n) => (id, n)))
        {
            await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(id, offers: n + 1), $"cle-{id}");
        }

        // Le fournisseur rend la même chose à toutes, et des annonces que notre base a aussi.
        _provider.Give([.. Enumerable.Range(0, 6).Select(Found), .. Enumerable.Range(10, 6).Select(n => Found(n) with { Company = $"Sawa {n}" })]);
        var calls = ids.SelectMany(id => new[] { "un", "un", "deux" }.Select(k => _api.Send(access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: $"{k}-{id:N}"))).ToList();
        calls.AddRange(Enumerable.Range(0, 3).Select(n => _api.Send(access, HttpMethod.Post, Url, Ask(Guid.CreateVersion7(), offers: 4), $"plus-{n}")));
        var turns = Enumerable.Range(0, 3).Select(_ => _api.RunJobs()).ToList();
        var answers = await Task.WhenAll(calls);
        await Task.WhenAll(turns);
        for (var n = 0; n < 4; n++)
        {
            await _api.RunJobs();
        }

        Say(string.Join(' ', answers.GroupBy(a => (int)a.StatusCode).Select(g => $"{g.Key}x{g.Count()}")));
        Say(await Ledger());
        Assert.DoesNotContain(answers, a => a.StatusCode == HttpStatusCode.InternalServerError);
        await Ends();
        var balance = await _api.Balance(access);
        var sum = await Number("SELECT coalesce(-sum(amount), 0)::int FROM credit_entries WHERE kind IN ('debit','refund')");
        Assert.Equal(30 - sum, balance);
        // Le prix de chaque recherche est celui de son total, et aucune annonce n'est payée deux fois.
        var price = await Number("SELECT coalesce(sum((n + 1) / 2), 0)::int FROM (SELECT count(*) AS n FROM job_search_results GROUP BY search_id) c");
        Assert.Equal(price, sum);
        Assert.Equal(await Rows("job_search_results"), await Number("SELECT count(DISTINCT posting->>'company')::int FROM job_search_results"));
    }

    [Fact]
    public async Task A1_a_cut_during_the_save_then_a_restart_debits_once()
    {
        var (access, id) = await Bought(6);
        _provider.Give(Found(1), Found(2));
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        using var stop = new CancellationTokenSource();
        _provider.OnFind = call =>
        {
            if (call == 1)
            {
                stop.Cancel();
            }
        };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _api.Factory.Services.GetRequiredService<AiJobRunner>().RunOnce(stop.Token));
        Say($"après la coupure : {await State(access, id)} solde {await _api.Balance(access)}");
        await _api.RunJobs();
        Say($"après la reprise : {await State(access, id)} solde {await _api.Balance(access)} appels {_provider.Calls}");
        Assert.Equal(16, await _api.Balance(access));
        // Rejouée après la fin : rien ne bouge.
        var userId = await _api.UserId(access);
        var jobId = (await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un")).GetProperty("jobId").GetGuid();
        using (var scope = _api.Factory.Services.CreateScope())
        {
            var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
            var again = await dispatcher.Send(new SaveJobSearchResultsCommand(
                userId, jobId, id, [new JobPosting("Comptable", "Rejoué", "Douala", "x", "https://r.exemple.test/1", "r", null)]), Ct);
            Say($"rejeu : {again}");
        }

        Assert.Equal((16, 8), (await _api.Balance(access), await Rows("job_search_results")));
        await Ends();
    }

    [Fact]
    public async Task A1_the_key_of_elsewhere_does_not_give_a_free_provider_search()
    {
        var (access, id) = await Bought(6);
        _provider.Give(Found(1));
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        using var direct = await _api.Send(access, HttpMethod.Post, Url, Ask(Guid.CreateVersion7(), job: "Vendeur", isElsewhere: true), "un");
        await _api.RunJobs();
        await _api.RunJobs();
        using var after = await _api.Send(access, HttpMethod.Post, Url, Ask(Guid.CreateVersion7(), job: "Vendeur", isElsewhere: true), "un");
        Say($"{(int)direct.StatusCode} {(int)after.StatusCode} appels {_provider.Calls} solde {await _api.Balance(access)} recherches {await Rows("job_searches")}");
        Assert.Equal((HttpStatusCode.Conflict, HttpStatusCode.Conflict, 1, 1), (direct.StatusCode, after.StatusCode, _provider.Calls, await Rows("job_searches")));
    }

    // ---------- 3. double vente ----------

    [Theory]
    [InlineData("")]
    [InlineData("Cameroun")]
    [InlineData("Remote")]
    public async Task A3_a_copy_without_its_town_is_not_sold_again(string location)
    {
        var access = await Buyer(20);
        await Posting("Comptable", "Sotraco SA", "Douala");
        await Posting("Comptable", "Autre", "Douala");
        var id = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(id), "achat");
        _provider.Give(Found(1) with { Company = "Sotraco SA", Location = location }, Found(2));
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        await _api.RunJobs();
        var companies = await Companies(access, id);
        Say($"{string.Join(" | ", companies)} ; solde {await _api.Balance(access)}");
        Assert.Single(companies, c => c.StartsWith("Sotraco", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A3_a_posting_of_our_base_with_its_real_print_is_not_sold_by_a_direct_search()
    {
        var access = await Buyer(20);
        await Posting("Comptable", "Sotraco SA", "Douala");
        await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(Guid.CreateVersion7()), "achat");
        _provider.Give(Found(1) with { Company = "SOTRACO S.A".Replace(".", "", StringComparison.Ordinal), Title = "Comptable (H/F)", Location = "Douala, Littoral, Cameroun" }, Found(2));
        var id = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, Url, Ask(id, isElsewhere: true), "ailleurs");
        await _api.RunJobs();
        var companies = await Companies(access, id);
        Say($"{string.Join(" | ", companies)} ; solde {await _api.Balance(access)}");
        Assert.Equal("Ailleurs 2 (Douala)", Assert.Single(companies));
    }

    [Theory]
    [InlineData("CM", "Douala", "Douala")]
    [InlineData("CA", "Montréal, QC", "Montréal, QC")]
    [InlineData("CA", "Toronto, ON, Canada", "Toronto, ON")]
    [InlineData("CM", "Douala", "Douala, CM")]
    [InlineData("CM", "Douala, Cameroun", "Douala, Cameroun")]
    public async Task A3_everywhere_the_same_remote_posting_is_not_sold_twice(string country, string ours, string theirs)
    {
        var access = await Buyer(20);
        await Posting("Comptable", "Sotraco SA", ours, country: country, isRemote: true);
        var id = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(id, countryCode: ""), "achat");
        _provider.Give(Found(1) with { Company = "Sotraco SA", Location = theirs }, Found(2));
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        await _api.RunJobs();
        var companies = await Companies(access, id);
        Say($"{string.Join(" | ", companies)} ; solde {await _api.Balance(access)}");
        Assert.Single(companies, c => c.StartsWith("Sotraco", StringComparison.Ordinal));
    }

    [Theory]
    // Même fiche, « partout » chez le fournisseur : le lieu ne dit pas le pays.
    [InlineData("", "Sotraco SA", "Douala", "https://ailleurs.exemple.test/z")]
    // Même page, l'employeur écrit autrement.
    [InlineData("CM", "Groupe Sotraco", "Douala", "https://emploi.exemple.test/offre/12")]
    public async Task A3_a_posting_of_the_provider_is_not_sold_again_by_our_base(string countryCode, string company, string location, string link)
    {
        var access = await Buyer(20);
        _provider.Give(Found(1) with { Company = company, Location = location, Links = [link] });
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, Url, Ask(Guid.CreateVersion7(), countryCode: countryCode, isElsewhere: true), "ailleurs");
        await _api.RunJobs();
        Assert.Equal(19, await _api.Balance(access));
        // La nuit suivante, notre base lit la même annonce.
        await Posting("Comptable", "Sotraco SA", "Douala", isRemote: true, url: "https://emploi.exemple.test/offre/12");
        var count = await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Post, $"{Url}/count", new { job = "Comptable", town = "", countryCode = "CM", isRemote = false });
        using var again = await _api.Send(access, HttpMethod.Post, Url, Ask(Guid.CreateVersion7()), "achat");
        Say($"compte {count.GetProperty("offers").GetInt32()} ; achat {(int)again.StatusCode} ; solde {await _api.Balance(access)}");
        Assert.Equal(19, await _api.Balance(access));
    }

    // ---------- 4. propriété ----------

    [Fact]
    public async Task A4_nothing_of_another_account_answers()
    {
        var (owner, id) = await Bought(6);
        _provider.Give(Found(1));
        var asked = await _api.Expect(HttpStatusCode.Accepted, owner, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "partagee");
        var stranger = await Buyer(20, "699999999");
        var statuses = new List<int>();
        foreach (var (method, path) in new[]
        {
            (HttpMethod.Get, $"{Url}/{id}"), (HttpMethod.Post, $"{Url}/{id}/elsewhere"), (HttpMethod.Post, $"{Url}/{id}/ranking"),
            (HttpMethod.Get, $"/api/v1/me/ai-jobs/{asked.GetProperty("jobId").GetGuid()}"),
            (HttpMethod.Get, $"/api/v1/ai-jobs/{asked.GetProperty("jobId").GetGuid()}"),
        })
        {
            using var answer = await _api.Send(stranger, method, path, key: method == HttpMethod.Post ? "partagee" : null);
            statuses.Add((int)answer.StatusCode);
        }

        using var missing = await _api.Send(stranger, HttpMethod.Post, $"{Url}/{Guid.CreateVersion7()}/elsewhere", key: "partagee");
        using var foreign = await _api.Send(stranger, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "partagee");
        var (a, b) = (await CandidateApi.Body(missing), await CandidateApi.Body(foreign));
        Say($"{string.Join(' ', statuses)} ; {a.GetProperty("code")} {b.GetProperty("code")} ; solde {await _api.Balance(stranger)}");
        Assert.All(statuses, s => Assert.Equal(404, s));
        Assert.Equal(a.GetProperty("code").GetString(), b.GetProperty("code").GetString());
        Assert.Equal(20, await _api.Balance(stranger));
    }

    // ---------- 5. textes non sûrs, 7. lectures ----------

    [Fact]
    public async Task A5_hostile_postings_stay_harmless()
    {
        var (access, id) = await Bought(1);
        var good = "https://ok.exemple.test/";
        _provider.Give(
            Found(1) with { Links = ["javascript:alert(1)"] },
            Found(2) with { Links = ["http://ok.exemple.test/2"] },
            Found(3) with { Links = ["https://169.254.169.254/latest"] },
            Found(4) with { Links = ["https://[::1]/a", "https://localhost/a", "https://10.0.0.1/", "https://0x7f.0.0.1/"] },
            Found(5) with { Links = ["javascript:alert(1)", good + "5"], Title = "<script>alert(1)</script>Comptable\0", Text = "<img src=x onerror=alert(1)>\0 \uD800 " + new string('x', 400) },
            Found(6) with { Links = [good + "6"], Text = new string('é', 3_000_000), Company = new string('c', 500_000), Location = new string('l', 500_000) },
            new FoundPosting(null!, null!, null!, null!, [good + "7"], null, null),
            Found(8) with { Links = [good + "8"], Text = null!, Company = null!, Location = null! },
            Found(9) with { Links = [good + "9"], PostedOn = DateOnly.MinValue },
            Found(10) with { Links = [good + "10"], ExpiresOn = DateOnly.MinValue });
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        await _api.RunJobs();
        await _api.RunJobs();
        var search = await _api.Read(access, $"{Url}/{id}");
        var text = search.GetRawText();
        Say($"{await State(access, id)} ; {text.Length} caractères ; appels {_provider.Calls}");
        foreach (var offer in search.GetProperty("offers").EnumerateArray())
        {
            Say(offer.GetRawText()[..Math.Min(260, offer.GetRawText().Length)]);
        }

        Assert.DoesNotContain("javascript", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\\u003C", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("169.254", text, StringComparison.Ordinal);
        Assert.Equal(4, search.GetProperty("offers").GetArrayLength());
    }

    [Fact]
    public async Task A5_a_date_in_the_far_future_does_not_come_first()
    {
        var (access, id) = await Bought(1);
        _provider.Give(Found(1) with { PostedOn = new DateOnly(9999, 12, 31) }, Found(2) with { PostedOn = Today });
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        await _api.RunJobs();
        var dates = (await _api.Read(access, $"{Url}/{id}")).GetProperty("offers").EnumerateArray().Select(o => o.GetProperty("postedOn").GetString()).ToList();
        Say(string.Join(' ', dates));
        Assert.DoesNotContain("9999-12-31", dates);
    }

    [Fact]
    public async Task A7_no_answer_nor_log_tells_the_provider_or_the_posting()
    {
        var (access, id) = await Bought(6);
        _provider.IsDown = true;
        var seen = new List<string>();
        using (var asked = await _api.Send(access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un"))
        {
            seen.Add((await CandidateApi.Body(asked)).GetRawText());
        }

        seen.Add((await _api.Read(access, $"{Url}/{id}")).GetRawText());
        await _api.RunJobs();
        seen.Add((await _api.Read(access, $"{Url}/{id}")).GetRawText());
        seen.Add((await _api.Read(access, Url)).GetRawText());
        using (var refused = await _api.Send(access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "deux"))
        {
            seen.Add((await CandidateApi.Body(refused)).GetRawText());
        }

        _provider.IsDown = false;
        var access2 = await Buyer(20, "699999999");
        await Posting("Comptable", "Secrete SARL", "Douala");
        var id2 = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Created, access2, HttpMethod.Post, Url, Ask(id2, offers: 6), "a");
        // Plus d'annonces que voulu : celles de trop ne se voient nulle part.
        _provider.Give([.. Enumerable.Range(0, 12).Select(n => Found(n) with { Title = $"Titre-{n}" })]);
        await _api.Expect(HttpStatusCode.Accepted, access2, HttpMethod.Post, $"{Url}/{id2}/elsewhere", key: "b");
        await _api.RunJobs();
        await _api.RunJobs();
        var given = (await _api.Read(access2, $"{Url}/{id2}")).GetRawText();
        var unpaid = Enumerable.Range(0, 12).Count(n => given.Contains($"\"Titre-{n}\"", StringComparison.Ordinal));
        var logs = string.Join('\n', _logs.Entries.Where(e => !e.Category.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)).Select(e => e.Text));
        Say($"{unpaid} titres du fournisseur montrés ; {_logs.Entries.Count} lignes de journal");
        Say(string.Join('\n', _logs.Entries.Select(e => e.Text).Where(l => l.Contains("Recherche", StringComparison.Ordinal) || l.Contains("tentative", StringComparison.Ordinal)).Distinct().Take(10)));
        foreach (var body in seen)
        {
            Assert.DoesNotContain("apify", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("usd", body, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Equal(4, unpaid);
        Assert.DoesNotContain("Titre-", logs, StringComparison.Ordinal);
        Assert.DoesNotContain("Secrete", logs, StringComparison.Ordinal);
        Assert.DoesNotContain("Comptable", logs, StringComparison.Ordinal);
    }

    // ---------- 6. compteurs ----------

    [Fact]
    public async Task A6_the_counts_follow_the_day_of_the_demand()
    {
        var (access, id) = await Bought(6);
        var userId = await _api.UserId(access);
        _provider.Give(Found(1), Found(2), Found(3), Found(4));

        await _api.Sql("UPDATE job_searches SET requested_at = requested_at - interval '29 days'; UPDATE job_search_tasks SET requested_at = requested_at - interval '29 days'");
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        var running = await Counts(userId);
        await _api.RunJobs();
        var done = await Counts(userId);
        _api.Time.Advance(TimeSpan.FromDays(2));
        var later = await Counts(userId);
        _api.Time.Advance(TimeSpan.FromDays(29));
        var gone = await Counts(userId);
        Say($"en cours {running}\nfinie {done}\ndeux jours après {later}\n31 jours après {gone}");
        Assert.Equal((10, 1), (running.OffersInMonth, running.PendingInDay));
        Assert.Equal((10, 0), (done.OffersInMonth, done.PendingInDay));
        Assert.Equal(4, later.OffersInMonth);
        Assert.Equal(0, gone.OffersInMonth);
    }

    [Fact]
    public async Task A6_three_hundred_offers_hold_with_searches_running()
    {
        var (access, id) = await Bought(6);
        var userId = await _api.UserId(access);
        await OldOffers(userId, 291);
        using var elsewhere = await _api.Send(access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        Say($"297 reçues, 4 demandées : {(int)elsewhere.StatusCode} {(await CandidateApi.Body(elsewhere)).GetRawText()}");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, elsewhere.StatusCode);
        await _api.Sql("DELETE FROM job_search_results WHERE id = (SELECT id FROM job_search_results WHERE posting->>'title' = 'A' LIMIT 1)");
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        for (var n = 100; n < 110; n++)
        {
            await Posting("Comptable", $"Sawa {n}", "Douala");
        }

        // Les 4 en cours comptent : il ne reste rien à acheter.
        using var purchase = await _api.Send(access, HttpMethod.Post, Url, Ask(Guid.CreateVersion7()), "achat-2");
        Say($"{(int)purchase.StatusCode} {(await CandidateApi.Body(purchase)).GetProperty("code")} ; {await Counts(userId)}");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, purchase.StatusCode);
    }

    // ---------- outils ----------

    private Task RefreshBudget() => _api.Factory.Services.GetRequiredService<IProviderBudgetRefresh>().Refresh(Ct);

    private async Task<JobSearchCounts> Counts(Guid userId)
    {
        using var scope = _api.Factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IJobSearchRepository>().Count(userId, _api.Time.GetUtcNow(), Ct);
    }

    private async Task<string> State(string access, Guid id)
    {
        var search = await _api.Read(access, $"{Url}/{id}");
        return $"{search.GetProperty("status")} {search.GetProperty("offers").GetArrayLength()} offres, prix {search.GetProperty("price")}, elsewhere {search.GetProperty("elsewhere").GetRawText()}";
    }

    private async Task<List<string>> Companies(string access, Guid id) =>
        [.. (await _api.Read(access, $"{Url}/{id}")).GetProperty("offers").EnumerateArray().Select(o => $"{o.GetProperty("company").GetString()} ({o.GetProperty("location").GetString()})")];

    /// <summary>Toute tâche est finie, toute réservation a une fin, une seule.</summary>
    private async Task Ends()
    {
        Assert.Equal(0, await Number("SELECT count(*)::int FROM ai_jobs j WHERE NOT EXISTS (SELECT 1 FROM ai_job_completed_steps s WHERE s.job_id = j.id) AND j.kind = 'offers.search'"));
        Assert.Equal(0, await Number("SELECT count(*)::int FROM credit_reservations r WHERE NOT EXISTS (SELECT 1 FROM credit_reservation_completed_steps s WHERE s.reservation_id = r.id)"));
        Assert.Equal(0, await Number("SELECT count(*)::int FROM credit_balances WHERE available < 0"));
    }

    private Task<string> Errors() => _api.Db(db => db.Database.SqlQueryRaw<string>("""
        SELECT coalesce(string_agg(outcome || ' ' || coalesce(error_code, ''), ', '), '') AS "Value" FROM ai_job_completed_steps
        """).SingleAsync(Ct));

    private Task<string> Ledger() => _api.Db(db => db.Database.SqlQueryRaw<string>("""
        SELECT coalesce(string_agg(kind || ' ' || amount, ', ' ORDER BY created_at, id), '') AS "Value" FROM credit_entries WHERE kind IN ('debit','refund')
        """).SingleAsync(Ct));

    private Task<int> Number(string sql) => _api.Db(async db => (await db.Database.SqlQueryRaw<int>($"SELECT x.v AS \"Value\" FROM ({sql}) x(v)").ToListAsync(Ct))[0]);

    private Task<int> Rows(string table) => Number($"SELECT count(*)::int FROM {table}");

    private static FoundPosting Found(int n) => new(
        "Comptable", $"Ailleurs {n}", "Douala", "Tenir les comptes du mois.", [$"https://ailleurs.exemple.test/{n}"],
        Today.AddDays(-2), ExpiresOn: null, IsRemote: true);

    private static object Ask(
        Guid id, bool isElsewhere = false, string countryCode = "CM", string job = "Comptable", int offers = 10, DateOnly? from = null, DateOnly? to = null) => new
        {
            id,
            job,
            town = "",
            countryCode,
            offers,
            isRemote = countryCode.Length == 0,
            from,
            to,
            language = "fr",
            isElsewhere,
        };

    private async Task<string> Buyer(int credits, string number = "612345678")
    {
        var access = await _api.SignUpWithGlobalCv(number);
        var userId = await _api.UserId(access);
        await _api.Sql($"UPDATE credit_balances SET available = {credits}, offered = 0 WHERE user_id = '{userId}'");
        return access;
    }

    private async Task<(string Access, Guid SearchId)> Bought(int postings)
    {
        var access = await Buyer(17 + JobSearchRules.PriceOf(postings));
        for (var n = 0; n < postings; n++)
        {
            await Posting("Comptable", $"Sawa {n}", "Douala");
        }

        var id = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(id), $"cle-{id}");
        await _api.RunJobs();
        _api.Time.Advance(TimeSpan.FromSeconds(1));
        return (access, id);
    }

    private async Task Posting(
        string title, string company, string location, DateOnly? postedOn = null, string country = "CM", bool isRemote = false, string? url = null)
    {
        var (id, source, page) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        var print = PostingFingerprint.Of(country, title, company, location, "Corps");
        var sheet = JsonSerializer.Serialize(
            new { title, company, location, contractType = "cdi", missions = new[] { "Tenir les comptes." }, skills = Array.Empty<string>(), education = "", experience = "", language = "fr", deadline = (string?)null },
            JsonSerializerOptions.Web).Replace("'", "''", StringComparison.Ordinal).Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal);
        await _api.Sql($"""
            INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, posted_on, visible_until)
            VALUES ('{id}', '{country}', {(isRemote ? "true" : "false")}, false, ARRAY['trade:2411'], '{postedOn ?? Today.AddDays(-1):yyyy-MM-dd}', '{Today.AddDays(90):yyyy-MM-dd}');
            INSERT INTO job_posting_contents (posting_id, sheet, body, added_on) VALUES ('{id}', '{sheet}', 'Corps', '{Today:yyyy-MM-dd}');
            INSERT INTO job_posting_fingerprints (fingerprint, posting_id) VALUES ('{print}', '{id}');
            """);
        if (url is not null)
        {
            await _api.Sql($"""
                INSERT INTO job_sources (id, country_code, name, category, site_url, site_key, version)
                VALUES ('{source}', '{country}', 'Essai', '', 'https://{source}.test/', '{source}.test', 1);
                INSERT INTO source_pages (id, source_id, url, list_hash, first_seen_on, last_seen_on)
                VALUES ('{page}', '{source}', '{url}', 'h', '{Today:yyyy-MM-dd}', '{Today:yyyy-MM-dd}');
                INSERT INTO source_page_readings (page_id, night, list_hash, outcome, reason, posting_id)
                VALUES ('{page}', '{Today:yyyy-MM-dd}', 'h', 'kept', NULL, '{id}');
                """);
        }
    }

    private async Task OldOffers(Guid userId, int count)
    {
        for (var search = 0; count > 0; search++)
        {
            var id = Guid.CreateVersion7();
            var given = Math.Min(20, count);
            count -= given;
            await _api.Sql($$"""
                INSERT INTO job_searches (id, user_id, query, query_hash, requested_at)
                VALUES ('{{id}}', '{{userId}}', '{{"{{"}}"job":"Ancien","town":"","countryCode":"CM","language":"fr","offers":20{{"}}"}}', 'h{{search}}', '{{_api.Time.GetUtcNow().AddDays(-10):O}}');
                INSERT INTO job_search_results (id, user_id, search_id, position, posting, level, reason)
                SELECT gen_random_uuid(), '{{userId}}', '{{id}}', n, '{{"{{"}}"title":"A","company":"","location":"","text":"","url":"https://a.test/","source":""{{"}}"}}', NULL, ''
                FROM generate_series(1, {{given}}) n;
                """);
        }
    }

    private sealed class Provider : IJobSearchProvider
    {
        private IReadOnlyList<FoundPosting> _found = [];
        private int _calls;

        public int Calls => _calls;

        public bool IsDown { get; set; }

        public Action<int>? OnFind { get; set; }

        public void Give(params FoundPosting[] found) => _found = found;

        public async Task<IReadOnlyList<FoundPosting>> Find(JobSearchQuery query, CancellationToken cancellationToken)
        {
            await Task.Yield();
            var call = Interlocked.Increment(ref _calls);
            OnFind?.Invoke(call);
            return IsDown ? throw new JobSearchUnavailable() : _found;
        }
    }
}