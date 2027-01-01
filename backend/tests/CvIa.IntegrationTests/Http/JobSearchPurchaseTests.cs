using System.Collections.Concurrent;
using System.Data.Common;
using System.Net;
using System.Text.Json;

using CvIa.Application.Cv.Ports;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// UC-121 en E2E et sur PostgreSQL réel : obtenir les offres de notre base. C'est de l'argent : les demandes lancées ensemble ne débitent
/// jamais deux fois et le solde ne passe jamais sous zéro.
/// </summary>
public sealed class JobSearchPurchaseTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Url = "/api/v1/me/job-searches";

    private static readonly DateOnly Today = new(2026, 12, 25);

    private readonly CapturedLogs _logs = new();
    private readonly Commands _commands = new();
    private CandidateApi _api = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _api = await CandidateApi.Start(
            postgres, new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero),
            // Serilog tient la fabrique des journaux : un fournisseur ajouté ne recevrait rien.
            services =>
            {
                services.Replace(ServiceDescriptor.Singleton<ILoggerFactory>(_ => new LoggerFactory([_logs])));
                services.ConfigureDbContext<CvIaDbContext>(options => options.AddInterceptors(_commands));
            });
        await _api.Sql("""
            UPDATE prepared_countries SET ready_since = now() WHERE country_code = 'CM';
            INSERT INTO trades (code, name_fr, name_en) VALUES ('2411', 'Comptable', 'Accountant');
            INSERT INTO trade_names (name_key, trade_code, origin, created_at) VALUES ('comptable', '2411', 'seed', now());
            """);
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC121_R5_two_phones_paying_at_once_with_credits_for_one_are_debited_once()
    {
        var access = await Buyer(credits: 5);
        await Postings(30);

        var answers = await Task.WhenAll(Buy(access, Guid.CreateVersion7()), Buy(access, Guid.CreateVersion7()));

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.UnprocessableEntity], answers.Select(a => a.StatusCode).Order());
        var refused = await CandidateApi.Body(answers.Single(a => a.StatusCode == HttpStatusCode.UnprocessableEntity));
        Assert.Equal("INSUFFICIENT_CREDITS", refused.GetProperty("code").GetString());
        Assert.Equal(0, await _api.Balance(access));
        Assert.Equal((1L, 10L, 10L, 1L), await Written());
    }

    [Fact]
    public async Task UC121_R13_the_same_purchase_sent_twice_at_once_is_paid_once_and_answers_the_same()
    {
        var access = await Buyer(credits: 20);
        await Postings(30);
        var id = Guid.CreateVersion7();

        var answers = await Task.WhenAll(Buy(access, id), Buy(access, id));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Created], answers.Select(a => a.StatusCode).Order());
        var bodies = await Task.WhenAll(answers.Select(CandidateApi.Body));
        Assert.Equal(OfferIds(bodies[0]), OfferIds(bodies[1]));
        Assert.Equal(15, await _api.Balance(access));
        Assert.Equal((1L, 10L, 10L, 1L), await Written());
    }

    [Theory]
    [InlineData(5, HttpStatusCode.Created, 0)]
    [InlineData(4, HttpStatusCode.UnprocessableEntity, 4)]
    public async Task UC121_R3_a_balance_just_enough_pays_and_one_credit_short_writes_nothing(int credits, HttpStatusCode status, int left)
    {
        var access = await Buyer(credits);
        await Postings(10);

        using var answer = await Buy(access, Guid.CreateVersion7());

        Assert.Equal(status, answer.StatusCode);
        Assert.Equal(left, await _api.Balance(access));
        var paid = status == HttpStatusCode.Created ? 1L : 0L;
        Assert.Equal((paid, paid * 10, paid * 10, paid), await Written());
    }

    [Fact]
    public async Task UC121_R14_the_tenth_and_eleventh_purchases_sent_at_once_do_not_both_pass()
    {
        var access = await Buyer(credits: 50);
        await Postings(20);
        for (var n = 0; n < 9; n++)
        {
            using var bought = await Buy(access, Guid.CreateVersion7(), offers: 1);
            Assert.Equal(HttpStatusCode.Created, bought.StatusCode);
        }

        var answers = await Task.WhenAll(Buy(access, Guid.CreateVersion7(), offers: 1), Buy(access, Guid.CreateVersion7(), offers: 1));

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.UnprocessableEntity], answers.Select(a => a.StatusCode).Order());
        var refused = await CandidateApi.Body(answers.Single(a => a.StatusCode == HttpStatusCode.UnprocessableEntity));
        Assert.Equal("JOB_SEARCH_DAILY_LIMIT", refused.GetProperty("code").GetString());
        Assert.Equal(40, await _api.Balance(access));
    }

    [Fact]
    public async Task UC121_R13_the_same_key_for_another_search_is_refused_without_a_debit()
    {
        var access = await Buyer(credits: 20);
        await Postings(30);
        var id = Guid.CreateVersion7();
        using var first = await Buy(access, id, key: "cle");
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        // Une autre recherche avec la même clé, puis le même id avec une autre demande.
        await _api.Refused(HttpStatusCode.Conflict, "IDEMPOTENCY_KEY_REUSED", access, HttpMethod.Post, Url, Ask(Guid.CreateVersion7()), "cle");
        await _api.Refused(HttpStatusCode.Conflict, "IDEMPOTENCY_KEY_REUSED", access, HttpMethod.Post, Url, Ask(id, offers: 20), "cle");

        Assert.Equal(15, await _api.Balance(access));
        Assert.Equal((1L, 10L, 10L, 1L), await Written());
    }

    [Fact]
    public async Task UC121_R5_a_posting_withdrawn_between_the_count_and_the_purchase_is_not_paid()
    {
        var access = await Buyer(credits: 20);
        await Postings(4);
        var count = await _api.Expect(
            HttpStatusCode.OK, access, HttpMethod.Post, $"{Url}/count",
            new { job = "Comptable", town = "", countryCode = "CM", isRemote = false });
        Assert.Equal(4, count.GetProperty("offers").GetInt32());
        await _api.Sql($"UPDATE job_postings SET visible_until = '{Today.AddDays(-1):yyyy-MM-dd}' WHERE id IN (SELECT id FROM job_postings LIMIT 2)");

        using var answer = await Buy(access, Guid.CreateVersion7(), offers: 4);

        Assert.Equal(HttpStatusCode.Created, answer.StatusCode);
        var search = await CandidateApi.Body(answer);
        Assert.Equal((2, 1), (OfferIds(search).Count, search.GetProperty("price").GetInt32()));
        Assert.Equal(19, await _api.Balance(access));
    }

    [Fact]
    public async Task UC121_R13_an_obtained_posting_is_never_paid_again_and_the_old_list_is_given_back()
    {
        var access = await Buyer(credits: 20);
        await Postings(15);
        var (first, second) = (Guid.CreateVersion7(), Guid.CreateVersion7());

        var ten = await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(first), $"cle-{first}");
        _api.Time.Advance(TimeSpan.FromSeconds(1));
        var five = await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(second), $"cle-{second}");
        var third = Guid.CreateVersion7();
        await _api.Refused(HttpStatusCode.UnprocessableEntity, "JOB_SEARCH_NOTHING_NEW", access, HttpMethod.Post, Url, Ask(third), $"cle-{third}");

        Assert.Equal((10, 5), (OfferIds(ten).Count, OfferIds(five).Count));
        Assert.Equal((5, 3), (ten.GetProperty("price").GetInt32(), five.GetProperty("price").GetInt32()));
        Assert.Equal(12, await _api.Balance(access));
        Assert.Equal((2L, 15L, 15L, 2L), await Written());
        var count = await _api.Expect(
            HttpStatusCode.OK, access, HttpMethod.Post, $"{Url}/count",
            new { job = "comptable", town = "", countryCode = "CM", isRemote = false });
        Assert.Equal(second, count.GetProperty("previousSearchId").GetGuid());
        var options = await _api.Read(access, $"{Url}/options");
        Assert.Equal(285, options.GetProperty("remainingOffers").GetInt32());
        // Prises dans notre base, elles ne prennent rien sur le budget du fournisseur.
        Assert.Equal(0, await _api.Db(db => db.Database
            .SqlQuery<int>($"""SELECT count(*)::int AS "Value" FROM job_search_tasks WHERE purpose = 'elsewhere'""")
            .SingleAsync(Ct)));
    }

    [Fact]
    public async Task UC121_R7_the_offers_are_read_back_with_what_the_contract_says_and_open_without_ai()
    {
        var access = await Buyer(credits: 20);
        // Une annonce avec contact, réservée aux résidents ; une autre trop courte, avec son adresse.
        var (full, shortOne) = await TwoPostings();
        var id = Guid.CreateVersion7();

        var search = await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(id), $"cle-{id}");

        Assert.Equal(
            ("ready", "running", 1, 0),
            (search.GetProperty("status").GetString(), search.GetProperty("ranking").GetString(), search.GetProperty("price").GetInt32(),
                search.GetProperty("refundedCredits").GetInt32()));
        var elsewhere = search.GetProperty("elsewhere");
        // Sans fournisseur branché, rien à chercher ailleurs.
        Assert.Equal(
            ("none", false, 0, 0),
            (elsewhere.GetProperty("state").GetString(), elsewhere.GetProperty("isOpen").GetBoolean(), elsewhere.GetProperty("offers").GetInt32(),
                elsewhere.GetProperty("maxCredits").GetInt32()));
        var offers = search.GetProperty("offers").EnumerateArray().ToDictionary(o => o.GetProperty("title").GetString()!);
        Assert.Equal(JsonValueKind.Null, offers["Comptable"].GetProperty("url").ValueKind);
        Assert.True(offers["Comptable"].GetProperty("isResidentsOnly").GetBoolean());
        Assert.Equal("https://sawa.test/court", offers["Aide-comptable"].GetProperty("url").GetString());
        Assert.False(offers["Comptable"].TryGetProperty("source", out _));
        Assert.DoesNotContain("rh@sawa.test", search.GetRawText(), StringComparison.Ordinal);

        var resultId = offers["Comptable"].GetProperty("id").GetGuid();
        var opened = await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, $"{Url}/{id}/results/{resultId}/offer");
        Assert.Equal(JsonValueKind.Null, opened.GetProperty("jobId").ValueKind);
        var offer = await _api.Read(access, $"/api/v1/me/job-offers/{resultId}");
        Assert.Equal("ready", offer.GetProperty("status").GetString());
        var contact = offer.GetProperty("sheet").GetProperty("contact");
        Assert.Equal(("rh@sawa.test", ""), (contact.GetProperty("email").GetString(), contact.GetProperty("url").GetString()));
        // UC-113 R8 : « Mes offres » ne montre pas non plus l'adresse d'une annonce assez longue.
        var mine = await _api.Read(access, "/api/v1/me/offers");
        Assert.DoesNotContain("sawa.test/long", mine.GetRawText(), StringComparison.Ordinal);
        Assert.Contains("sawa.test/court", mine.GetRawText(), StringComparison.Ordinal);
        Assert.NotEqual(full, shortOne);
    }

    [Fact]
    public async Task UC121_R13_the_search_of_another_account_says_nothing_and_takes_nothing()
    {
        var owner = await Buyer(credits: 20);
        var stranger = await Buyer(credits: 20, number: "612345679");
        await Postings(5);
        var id = Guid.CreateVersion7();
        var search = await _api.Expect(HttpStatusCode.Created, owner, HttpMethod.Post, Url, Ask(id), $"cle-{id}");

        await _api.Expect(HttpStatusCode.NotFound, stranger, HttpMethod.Get, $"{Url}/{id}");
        await _api.Expect(HttpStatusCode.NotFound, stranger, HttpMethod.Post, $"{Url}/{id}/results/{OfferIds(search)[0]}/offer");
        await _api.Expect(HttpStatusCode.NotFound, stranger, HttpMethod.Post, $"{Url}/{id}/ranking", key: "tri");
        using var taken = await Buy(stranger, id);

        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.DoesNotContain("Sawa", (await CandidateApi.Body(taken)).GetRawText(), StringComparison.Ordinal);
        Assert.Equal(20, await _api.Balance(stranger));
        Assert.Equal((1L, 5L, 5L, 1L), await Written());
    }

    [Fact]
    public async Task UC121_R6_the_offers_stay_paid_when_the_ai_is_down_and_the_ranking_is_asked_again_for_free()
    {
        var access = await Buyer(credits: 20);
        await Postings(4);
        var id = Guid.CreateVersion7();
        _api.BreakAssistant(nameof(ICvAssistant.RankOffers));
        await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(id), $"cle-{id}");
        await _api.Refused(HttpStatusCode.Conflict, "JOB_SEARCH_RANKING_DONE", access, HttpMethod.Post, $"{Url}/{id}/ranking", key: "trop-tot");

        var failed = await RankedAs(access, id, "failed");
        _api.Time.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal(4, OfferIds(failed).Count);
        Assert.Equal(18, await _api.Balance(access));
        var asked = await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/ranking", key: "tri-1");
        var again = await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Url}/{id}/ranking", key: "tri-1");
        Assert.Equal(asked.GetProperty("jobId").GetGuid(), again.GetProperty("jobId").GetGuid());

        ((InterruptibleCvAssistant)_api.Factory.Services.GetRequiredService<ICvAssistant>()).Down.Clear();
        var done = await RankedAs(access, id, "done");

        Assert.All(done.GetProperty("offers").EnumerateArray(), o => Assert.NotEqual(JsonValueKind.Null, o.GetProperty("level").ValueKind));
        await _api.Refused(HttpStatusCode.Conflict, "JOB_SEARCH_RANKING_DONE", access, HttpMethod.Post, $"{Url}/{id}/ranking", key: "tri-2");
        Assert.Equal(18, await _api.Balance(access));
    }

    [Fact]
    public async Task UC121_nothing_personal_reaches_the_logs_and_the_search_leaves_with_the_account()
    {
        var access = await Buyer(credits: 20);
        await Postings(1);
        await TwoPostings();
        var id = Guid.CreateVersion7();
        // Les requêtes qui préparent le test écrivent ces mots en clair : seul ce qui suit compte.
        var before = _logs.Entries.Count;
        var search = await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(id), $"cle-{id}");
        await RankedAs(access, id, "done");
        await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, $"{Url}/{id}/results/{OfferIds(search)[0]}/offer");

        var written = string.Join('\n', _logs.Entries.Skip(before).Select(entry => entry.Text));
        Assert.Contains("ObtainOffersCommand", written, StringComparison.Ordinal);
        foreach (var secret in new[] { "rh@sawa.test", "Sawa Secret", "Kribi", "Awa Ngono" })
        {
            Assert.DoesNotContain(secret, written, StringComparison.Ordinal);
        }

        var userId = await _api.UserId(access);
        await _api.Sql($"DELETE FROM users WHERE id = '{userId}'");
        Assert.Equal(0, await _api.Db(db => db.Database
            .SqlQuery<int>($"""
                SELECT (SELECT count(*) FROM job_searches)::int + (SELECT count(*) FROM job_search_results)::int
                     + (SELECT count(*) FROM job_search_tasks)::int + (SELECT count(*) FROM obtained_postings)::int AS "Value"
                """)
            .SingleAsync(Ct)));
    }

    [Fact]
    public async Task UC121_the_reads_over_several_tables_use_their_indexes()
    {
        var access = await Buyer(credits: 20);
        await Postings(3);
        var id = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, Url, Ask(id), $"cle-{id}");
        await _api.Read(access, $"{Url}/{id}");
        await _api.Read(access, Url);
        await _api.Read(access, $"{Url}/options");
        using (var scope = _api.Factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IProviderBudgetRepository>()
                .CountSearchesSince(_api.Time.GetUtcNow().AddDays(-1), _api.Time.GetUtcNow().AddDays(-1), Ct);
        }

        var reads = _commands.Seen
            .Where(c => c.Sql.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase)
                && (c.Sql.Contains("job_search_tasks", StringComparison.Ordinal) || c.Sql.Contains("job_search_results r", StringComparison.Ordinal)))
            .DistinctBy(c => c.Sql)
            .ToList();

        // La recherche, ses offres, la liste, les limites et le budget du fournisseur.
        Assert.True(reads.Count >= 5, $"{reads.Count} lectures vues :\n{string.Join("\n\n", reads.Select(r => r.Sql))}");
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
            // Une ligne « Seq Scan » ne reste, séquentiels interdits, que faute d'index utilisable.
            Assert.DoesNotContain(plan, line => line.Contains("Seq Scan", StringComparison.Ordinal));
        }
    }

    /// <summary>Lance les tâches, en laissant passer le délai avant un nouvel essai, jusqu'à ce que le tri soit dans cet état.</summary>
    private async Task<JsonElement> RankedAs(string access, Guid id, string ranking)
    {
        for (var turn = 0; turn < 5; turn++)
        {
            await _api.RunJobs();
            var search = await _api.Read(access, $"{Url}/{id}");
            if (search.GetProperty("ranking").GetString() == ranking)
            {
                return search;
            }

            _api.Time.Advance(TimeSpan.FromMinutes(2));
        }

        Assert.Fail($"Le tri n'est pas « {ranking} ».\n" + string.Join('\n', _logs.Entries
            .Where(e => e.Level >= LogLevel.Warning).Select(e => e.Text)));
        return default;
    }

    private async Task<(Guid Full, Guid Short)> TwoPostings()
    {
        var full = await Posting("Comptable", "Sawa Secret", new string('a', 400), residents: true, "https://sawa.test/long", "rh@sawa.test");
        var shortOne = await Posting("Aide-comptable", "Sawa Court", "Appelez-nous.", residents: false, "https://sawa.test/court", null);
        return (full, shortOne);
    }

    private async Task<Guid> Posting(string title, string company, string body, bool residents, string url, string? email)
    {
        var (id, source, page) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        var sheet = $$"""{"title":"{{title}}","company":"{{company}}","location":"Kribi","contractType":"cdi","missions":["Tenir les comptes."],"skills":[],"education":"","experience":"","language":"fr","deadline":null}""";
        var night = $"{Today.AddDays(-1):yyyy-MM-dd}";
        await _api.Sql($$"""
            INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, posted_on, visible_until)
            VALUES ('{{id}}', 'CM', false, {{(residents ? "true" : "false")}}, ARRAY['trade:2411'], '{{Today:yyyy-MM-dd}}', '{{Today.AddDays(30):yyyy-MM-dd}}');
            INSERT INTO job_posting_contents (posting_id, sheet, body, added_on)
            VALUES ('{{id}}', '{{sheet.Replace("{", "{{").Replace("}", "}}")}}', '{{body}}', '{{night}}');
            INSERT INTO job_posting_contacts (posting_id, email, phone) VALUES ('{{id}}', {{(email is null ? "NULL" : $"'{email}'")}}, NULL);
            INSERT INTO job_posting_fingerprints (fingerprint, posting_id) VALUES ('{{id}}', '{{id}}');
            INSERT INTO job_sources (id, country_code, name, category, site_url, site_key, version)
            VALUES ('{{source}}', 'CM', 'Essai', '', 'https://{{source}}.test/', '{{source}}.test', 1);
            INSERT INTO source_pages (id, source_id, url, list_hash, first_seen_on, last_seen_on)
            VALUES ('{{page}}', '{{source}}', '{{url}}', 'h', '{{night}}', '{{night}}');
            INSERT INTO source_page_readings (page_id, night, list_hash, outcome, reason, posting_id)
            VALUES ('{{page}}', '{{night}}', 'h', 'kept', NULL, '{{id}}');
            """);
        return id;
    }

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

    private static object Ask(Guid id, int offers = 10) =>
        new { id, job = "Comptable", town = "", countryCode = "CM", offers, language = "fr" };

    private Task<HttpResponseMessage> Buy(string access, Guid id, int offers = 10, string? key = null) =>
        _api.Send(access, HttpMethod.Post, Url, Ask(id, offers), key ?? $"cle-{id}");

    private async Task<string> Buyer(int credits, string number = "612345678")
    {
        var access = await _api.SignUpWithGlobalCv(number);
        var userId = await _api.UserId(access);
        await _api.Sql($"UPDATE credit_balances SET available = {credits}, offered = 0 WHERE user_id = '{userId}'");
        return access;
    }

    private async Task Postings(int count)
    {
        for (var n = 0; n < count; n++)
        {
            var id = Guid.CreateVersion7();
            var sheet = $$"""{"title":"Comptable","company":"Sawa {{n}}","location":"Douala","contractType":"cdi","missions":["Tenir les comptes."],"skills":[],"education":"","experience":"","language":"fr","deadline":null}""";
            await _api.Sql($$"""
                INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, posted_on, visible_until)
                VALUES ('{{id}}', 'CM', false, false, ARRAY['trade:2411'], '{{Today.AddDays(-1):yyyy-MM-dd}}', '{{Today.AddDays(30):yyyy-MM-dd}}');
                INSERT INTO job_posting_contents (posting_id, sheet, body, added_on)
                VALUES ('{{id}}', '{{sheet.Replace("{", "{{").Replace("}", "}}")}}', 'Corps', '{{Today:yyyy-MM-dd}}');
                INSERT INTO job_posting_fingerprints (fingerprint, posting_id) VALUES ('{{id}}', '{{id}}');
                """);
        }
    }

    private static List<Guid> OfferIds(JsonElement search) =>
        [.. search.GetProperty("offers").EnumerateArray().Select(o => o.GetProperty("id").GetGuid())];

    private Task<(long Searches, long Offers, long Obtained, long Debits)> Written() => _api.Db(async db =>
    {
        var row = await db.Database.SqlQuery<string>($"""
            SELECT concat_ws(' ',
                (SELECT count(*) FROM job_searches),
                (SELECT count(*) FROM job_search_results),
                (SELECT count(*) FROM obtained_postings WHERE fingerprint NOT LIKE 'copy:%'),
                (SELECT count(*) FROM credit_entries WHERE kind = 'debit')) AS "Value"
            """).SingleAsync(Ct);
        var n = row.Split(' ').Select(long.Parse).ToArray();
        return (n[0], n[1], n[2], n[3]);
    });
}