using System.Collections.Concurrent;
using System.Data.Common;
using System.Net;
using System.Text.Json;

using CvIa.Application.Cv.Ports;
using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Infrastructure.JobSearches.Providers;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// UC-121 R8, R9, R11 en E2E et sur PostgreSQL réel : chercher ailleurs ce qui manque, au prix du total. Le fournisseur est un faux qui
/// compte ses appels, jamais Apify ; le worker est arrêté : le test lance lui-même ses tours.
/// </summary>
public sealed class JobSearchElsewhereTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Url = "/api/v1/me/job-searches";

    private static readonly DateOnly Today = new(2026, 12, 25);

    private readonly FakeProvider _provider = new();
    private readonly Commands _commands = new();
    private CandidateApi _api = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _api = await CandidateApi.Start(
            postgres, new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero),
            services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IJobSearchProvider>(_provider));
                services.ConfigureDbContext<CvIaDbContext>(options => options.AddInterceptors(_commands));
            });
        await _api.Sql("""
            UPDATE prepared_countries SET ready_since = now() WHERE country_code = 'CM';
            INSERT INTO trades (code, name_fr, name_en) VALUES ('2411', 'Comptable', 'Accountant');
            INSERT INTO trade_names (name_key, trade_code, origin, created_at) VALUES ('comptable', '2411', 'seed', now());
            """);
        await RefreshBudget();
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC121_R8_six_given_then_one_found_costs_four_credits_in_all()
    {
        var (access, id) = await Bought(postings: 6);
        _provider.Offers = 1;

        var asked = await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "ailleurs");

        Assert.Equal(2, asked.GetProperty("reservedCredits").GetInt32());
        Assert.Equal(15, await _api.Balance(access));
        var running = await _api.Read(access, $"{Url}/{id}");
        // La recherche reste prête, avec ses offres, pendant qu'on cherche ailleurs.
        Assert.Equal(("ready", 6, 3, 0), Summary(running));
        Assert.Equal(("running", 0, 0, 0, 0, 0), Elsewhere(running));
        var listed = Assert.Single((await _api.Read(access, Url)).EnumerateArray());
        Assert.Equal(("ready", 6), (listed.GetProperty("status").GetString(), listed.GetProperty("offerCount").GetInt32()));
        // Les offres données, plus celles encore demandées, sans compter deux fois : 10 sur 300.
        Assert.Equal(290, (await _api.Read(access, $"{Url}/options")).GetProperty("remainingOffers").GetInt32());

        await _api.RunJobs();

        var done = await _api.Read(access, $"{Url}/{id}");
        Assert.Equal(("ready", 7, 4, 1), Summary(done));
        Assert.Equal(("done", 0, 0, 1, 1, 1), Elsewhere(done));
        Assert.Equal("running", done.GetProperty("ranking").GetString());
        Assert.Equal(16, await _api.Balance(access));
        Assert.Equal(293, (await _api.Read(access, $"{Url}/options")).GetProperty("remainingOffers").GetInt32());
        Assert.Equal(7, await Count("obtained_postings WHERE fingerprint NOT LIKE 'copy:%'"));
        await _api.Refused(HttpStatusCode.Conflict, "JOB_SEARCH_ELSEWHERE_DONE", access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "encore");
        var again = await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "ailleurs");
        Assert.Equal((asked.GetProperty("jobId").GetGuid(), 2), (again.GetProperty("jobId").GetGuid(), again.GetProperty("reservedCredits").GetInt32()));

        // Le tri porte sur la liste entière.
        await _api.RunJobs();
        var ranked = await _api.Read(access, $"{Url}/{id}");
        Assert.Equal("done", ranked.GetProperty("ranking").GetString());
        Assert.All(ranked.GetProperty("offers").EnumerateArray(), o => Assert.NotEqual(JsonValueKind.Null, o.GetProperty("level").ValueKind));
        Assert.Single(_provider.Received);
    }

    [Theory]
    // 5 données pour 3 crédits, 1 trouvée : le total reste à 3.
    [InlineData(5, 1, "done", 6, 3, 2)]
    [InlineData(6, 0, "done", 6, 3, 2)]
    [InlineData(6, -1, "failed", 6, 3, 2)]
    public async Task UC121_R8_what_is_not_paid_comes_back(int given, int found, string state, int offers, int price, int refunded)
    {
        var (access, id) = await Bought(given);
        _provider.Offers = found;
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "ailleurs");

        await _api.RunJobs();

        var done = await _api.Read(access, $"{Url}/{id}");
        Assert.Equal(("ready", offers, price, refunded), Summary(done));
        var more = offers - given;
        Assert.Equal((state, 0, 0, more, 0, refunded), Elsewhere(done));
        Assert.Equal(20 - price, await _api.Balance(access));
        await _api.Refused(HttpStatusCode.Conflict, "JOB_SEARCH_ELSEWHERE_DONE", access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "encore");
    }

    [Fact]
    public async Task UC121_R6_an_ai_outage_does_not_lose_what_the_provider_found()
    {
        var (access, id) = await Bought(postings: 6);
        _provider.Offers = 2;
        _api.BreakAssistant(nameof(ICvAssistant.RankOffers));
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "ailleurs");

        for (var turn = 0; turn < 3; turn++)
        {
            await _api.RunJobs();
        }

        var done = await _api.Read(access, $"{Url}/{id}");
        Assert.Equal(("ready", 8, 4, 1), Summary(done));
        Assert.Equal("failed", done.GetProperty("ranking").GetString());
        Assert.Single(_provider.Received);
    }

    [Fact]
    public async Task UC121_R8_two_phones_asking_elsewhere_at_once_reserve_once()
    {
        var (access, id) = await Bought(postings: 6);

        var answers = await Task.WhenAll(
            _api.Send(access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un"),
            _api.Send(access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "deux"));

        Assert.Equal([HttpStatusCode.Accepted, HttpStatusCode.Conflict], answers.Select(a => a.StatusCode).Order());
        Assert.Equal(15, await _api.Balance(access));
        Assert.Equal(1, await Count("job_search_tasks WHERE purpose = 'complete'"));
    }

    [Fact]
    public async Task UC121_R8_the_same_demand_sent_twice_at_once_gives_one_task()
    {
        var (access, id) = await Bought(postings: 6);

        var answers = await Task.WhenAll(
            _api.Send(access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un"),
            _api.Send(access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un"));

        Assert.All(answers, a => Assert.Equal(HttpStatusCode.Accepted, a.StatusCode));
        var bodies = await Task.WhenAll(answers.Select(CandidateApi.Body));
        Assert.Equal(bodies[0].GetProperty("jobId").GetGuid(), bodies[1].GetProperty("jobId").GetGuid());
        Assert.Equal(15, await _api.Balance(access));
    }

    [Fact]
    public async Task UC121_R10_two_accounts_asking_for_the_last_search_of_the_budget_do_not_both_get_it()
    {
        var (first, one) = await Bought(postings: 6);
        var second = await Buyer(20, "699999999");
        var two = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Created, second, HttpMethod.Post, Url, Ask(two), $"cle-{two}");
        Budget.UsedUsd = 4.85m;
        await RefreshBudget();

        var answers = await Task.WhenAll(
            _api.Send(first, HttpMethod.Post, $"{Url}/{one}/elsewhere", key: "un"),
            _api.Send(second, HttpMethod.Post, $"{Url}/{two}/elsewhere", key: "un"));

        Assert.Equal([HttpStatusCode.Accepted, HttpStatusCode.UnprocessableEntity], answers.Select(a => a.StatusCode).Order());
        var refused = await CandidateApi.Body(answers.Single(a => a.StatusCode == HttpStatusCode.UnprocessableEntity));
        Assert.Equal("JOB_SEARCH_ELSEWHERE_CLOSED", refused.GetProperty("code").GetString());
        Assert.Equal(15 + 17, await _api.Balance(first) + await _api.Balance(second));
    }

    [Fact]
    public async Task UC121_R10_with_a_closed_budget_a_ready_country_works_without_elsewhere()
    {
        Budget.UsedUsd = 4.90m;
        await RefreshBudget();
        var (access, id) = await Bought(postings: 6);

        var search = await _api.Read(access, $"{Url}/{id}");

        Assert.Equal(("ready", 6, 3, 0), Summary(search));
        Assert.Equal(("none", 0, 0, 0, 0, 0), Elsewhere(search));
        Assert.False(search.GetProperty("elsewhere").GetProperty("isOpen").GetBoolean());
        await _api.Refused(HttpStatusCode.UnprocessableEntity, "JOB_SEARCH_ELSEWHERE_CLOSED", access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        Assert.Equal(17, await _api.Balance(access));
    }

    [Fact]
    public async Task UC121_R8_the_route_asks_for_a_key_an_owner_and_a_session()
    {
        var (_, id) = await Bought(postings: 6);
        var stranger = await Buyer(20, "699999999");
        var owner = await Buyer(20, "677777777");

        await _api.Expect(HttpStatusCode.NotFound, stranger, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        await _api.Refused(HttpStatusCode.BadRequest, "IDEMPOTENCY_KEY_REQUIRED", owner, HttpMethod.Post, $"{Url}/{id}/elsewhere");
        using var anonymous = await _api.Send(null, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(20, await _api.Balance(stranger));
        Assert.Empty(_provider.Received);
    }

    [Fact]
    public async Task UC121_R9_a_search_gone_straight_to_the_provider_is_not_completed()
    {
        var access = await Buyer(20);
        _provider.Offers = 3;
        var id = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, Url, Ask(id, isElsewhere: true), $"cle-{id}");
        await _api.Refused(HttpStatusCode.Conflict, "JOB_SEARCH_ELSEWHERE_DONE", access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");

        await _api.RunJobs();

        var search = await _api.Read(access, $"{Url}/{id}");
        Assert.Equal(("ready", 3, 2, 3), Summary(search));
        Assert.Equal(("none", 0, 0, 0, 0, 0), Elsewhere(search));
        Assert.Equal(18, await _api.Balance(access));
        Assert.Equal(3, await Count("obtained_postings WHERE fingerprint NOT LIKE 'copy:%'"));
    }

    [Fact]
    public async Task UC121_R12_a_posting_obtained_from_our_base_is_not_given_again_by_the_provider()
    {
        var access = await Buyer(20);
        _provider.Offers = 2;
        await Postings(6);
        // Notre base connaît aussi la première annonce du fournisseur : même pays, poste, employeur et ville.
        var same = _provider.Posting(0);
        var print = PostingFingerprint.Of("CM", same.Title, same.Company, same.Location, same.Text);
        await _api.Sql($"""
            INSERT INTO job_posting_fingerprints (fingerprint, posting_id)
            SELECT '{print}', id FROM job_postings LIMIT 1
            """);
        var id = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(id), $"cle-{id}");
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");

        await _api.RunJobs();

        var search = await _api.Read(access, $"{Url}/{id}");
        Assert.Equal(("ready", 7, 4, 1), Summary(search));
        Assert.DoesNotContain("Ailleurs 0", search.GetRawText(), StringComparison.Ordinal);
        Assert.Contains("Ailleurs 1", search.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC121_R11_everywhere_gives_the_remote_offers_of_the_ready_countries_then_asks_the_provider()
    {
        var access = await Buyer(20);
        await Postings(2, isRemote: true);
        await Postings(3);
        _provider.Offers = 1;
        var id = Guid.CreateVersion7();

        var bought = await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(id, countryCode: ""), $"cle-{id}");

        Assert.Equal(("ready", 2, 1, 0), Summary(bought));
        Assert.Equal(("none", 8, 4, 0, 0, 0), Elsewhere(bought));
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        await _api.RunJobs();
        var search = await _api.Read(access, $"{Url}/{id}");
        Assert.Equal(("ready", 3, 2, 3), Summary(search));
        Assert.True(_provider.Received[0].IsRemote);
        Assert.Equal("", _provider.Received[0].CountryCode);
    }

    [Fact]
    public async Task UC121_R13_an_empty_completion_counts_as_an_empty_search_even_of_an_old_one()
    {
        var (access, id) = await Bought(postings: 6);
        _provider.Offers = 0;
        await _api.Sql("UPDATE job_searches SET requested_at = requested_at - interval '29 days'");
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        var userId = await _api.UserId(access);

        var running = await Counts(userId);
        await _api.RunJobs();
        // La recherche passe 30 jours : sa recherche vide compte toujours au jour où elle a été faite.
        await _api.Sql("UPDATE job_searches SET requested_at = requested_at - interval '2 days'");
        var done = await Counts(userId);

        Assert.Equal((0, 0, 10, 1, 0), (running.InDay, running.EmptyInDay, running.OffersInMonth, running.PendingInDay, running.EmptyInMonth));
        Assert.Equal((0, 1, 0, 0, 1), (done.InDay, done.EmptyInDay, done.OffersInMonth, done.PendingInDay, done.EmptyInMonth));
    }

    [Fact]
    public async Task UC121_R8_the_reads_of_a_completed_search_use_their_indexes()
    {
        var (access, id) = await Bought(postings: 6);
        _provider.Offers = 1;
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/elsewhere", key: "un");
        await _api.RunJobs();
        await _api.Read(access, $"{Url}/{id}");
        await _api.Read(access, Url);
        await _api.Read(access, $"{Url}/options");

        var reads = _commands.Seen
            .Where(c => c.Sql.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase)
                && (c.Sql.Contains("job_search_tasks", StringComparison.Ordinal) || c.Sql.Contains("job_search_results r", StringComparison.Ordinal)))
            .DistinctBy(c => c.Sql)
            .ToList();

        Assert.True(reads.Count >= 5, $"{reads.Count} lectures vues");
        await using var connection = new NpgsqlConnection(await _api.Db(db => Task.FromResult(db.Database.GetConnectionString()!)));
        await connection.OpenAsync(Ct);
        await using (var off = new NpgsqlCommand("SET enable_seqscan = off", connection))
        {
            await off.ExecuteNonQueryAsync(Ct);
        }

        foreach (var (sql, parameters) in reads)
        {
            await using var command = new NpgsqlCommand("EXPLAIN " + sql, connection);
            command.Parameters.AddRange(parameters);
            await using var reader = await command.ExecuteReaderAsync(Ct);
            var plan = new List<string>();
            while (await reader.ReadAsync(Ct))
            {
                plan.Add(reader.GetString(0));
            }

            TestContext.Current.TestOutputHelper?.WriteLine(sql + "\n" + string.Join('\n', plan) + "\n");
            Assert.DoesNotContain(plan, line => line.Contains("Seq Scan", StringComparison.Ordinal));
        }
    }

    private ScriptedProviderUsage Budget => _api.Factory.Services.GetRequiredService<ScriptedProviderUsage>();

    private Task RefreshBudget() => _api.Factory.Services.GetRequiredService<IProviderBudgetRefresh>().Refresh(Ct);

    private async Task<JobSearchCounts> Counts(Guid userId)
    {
        using var scope = _api.Factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IJobSearchRepository>().Count(userId, _api.Time.GetUtcNow(), Ct);
    }

    private static (string, int, int, int) Summary(JsonElement search) => (
        search.GetProperty("status").GetString()!, search.GetProperty("offers").GetArrayLength(), search.GetProperty("price").GetInt32(),
        search.GetProperty("refundedCredits").GetInt32());

    private static (string, int, int, int, int, int) Elsewhere(JsonElement search)
    {
        var elsewhere = search.GetProperty("elsewhere");
        int Number(string name) => elsewhere.GetProperty(name).GetInt32();
        return (elsewhere.GetProperty("state").GetString()!, Number("offers"), Number("maxCredits"), Number("foundOffers"), Number("credits"),
            Number("refundedCredits"));
    }

    private static object Ask(Guid id, bool isElsewhere = false, string countryCode = "CM") => new
    {
        id,
        job = "Comptable",
        town = "",
        countryCode,
        offers = 10,
        isRemote = countryCode.Length == 0,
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
        var access = await Buyer(20);
        await Postings(postings);
        var id = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(id), $"cle-{id}");
        // Le tri de l'achat passe d'abord : les tours suivants ne concernent que la recherche ailleurs.
        await _api.RunJobs();
        _api.Time.Advance(TimeSpan.FromSeconds(1));
        return (access, id);
    }

    private async Task Postings(int count, bool isRemote = false)
    {
        for (var n = 0; n < count; n++)
        {
            var id = Guid.CreateVersion7();
            var sheet = $$"""{"title":"Comptable","company":"Sawa {{id}}","location":"Douala","contractType":"cdi","missions":["Tenir les comptes."],"skills":[],"education":"","experience":"","language":"fr","deadline":null}""";
            await _api.Sql($$"""
                INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, posted_on, visible_until)
                VALUES ('{{id}}', 'CM', {{(isRemote ? "true" : "false")}}, false, ARRAY['trade:2411'], '{{Today.AddDays(-1):yyyy-MM-dd}}', '{{Today.AddDays(30):yyyy-MM-dd}}');
                INSERT INTO job_posting_contents (posting_id, sheet, body, added_on)
                VALUES ('{{id}}', '{{sheet.Replace("{", "{{").Replace("}", "}}")}}', 'Corps', '{{Today:yyyy-MM-dd}}');
                INSERT INTO job_posting_fingerprints (fingerprint, posting_id) VALUES ('{{id}}', '{{id}}');
                """);
        }
    }

    private Task<int> Count(string from) => _api.Db(db =>
#pragma warning disable EF1002 // Une table écrite dans le test.
        db.Database.SqlQueryRaw<int>($"""SELECT count(*)::int AS "Value" FROM {from}""").SingleAsync(Ct));
#pragma warning restore EF1002

    private sealed class Commands : DbCommandInterceptor
    {
        public ConcurrentQueue<(string Sql, NpgsqlParameter[] Parameters)> Seen { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Seen.Enqueue((command.CommandText, [.. command.Parameters.Cast<NpgsqlParameter>().Select(p => p.Clone())]));
            return ValueTask.FromResult(result);
        }
    }

    /// <summary><see cref="Offers"/> annonces à chaque appel ; négatif : le fournisseur est en panne.</summary>
    private sealed class FakeProvider : IJobSearchProvider
    {
        public int Offers { get; set; }

        public List<JobSearchQuery> Received { get; } = [];

        public FoundPosting Posting(int n) => new(
            "Comptable", $"Ailleurs {n}", "Douala", "Tenir les comptes du mois.", [$"https://ailleurs.exemple.test/{n}"],
            Today.AddDays(-2), ExpiresOn: null, IsRemote: true);

        public Task<IReadOnlyList<FoundPosting>> Find(JobSearchQuery query, CancellationToken cancellationToken)
        {
            Received.Add(query);
            return Offers < 0
                ? throw new JobSearchUnavailable()
                : Task.FromResult<IReadOnlyList<FoundPosting>>([.. Enumerable.Range(0, Offers).Select(Posting)]);
        }
    }
}