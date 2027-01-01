using System.Net;
using System.Text.Json;

using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-121 en E2E et sur PostgreSQL réel : compter gratuitement, et la liste qui donnera exactement ce nombre.</summary>
public sealed class JobSearchCountTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string CountUrl = "/api/v1/me/job-searches/count";

    private static readonly DateOnly Today = new(2026, 12, 25);

    private readonly CapturedLogs _logs = new();
    private CandidateApi _api = null!;
    private string _connection = "";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _api = await CandidateApi.Start(
            postgres, new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero),
            // Serilog tient la fabrique des journaux : un fournisseur ajouté ne recevrait rien.
            services => services.Replace(ServiceDescriptor.Singleton<ILoggerFactory>(_ => new LoggerFactory([_logs]))));
        _connection = await _api.Db(db => Task.FromResult(db.Database.GetConnectionString()!));
        await _api.Sql("""
            UPDATE prepared_countries SET ready_since = now() WHERE country_code = 'CM';
            INSERT INTO trades (code, name_fr, name_en) VALUES ('2411', 'Comptable', 'Accountant');
            INSERT INTO trade_names (name_key, trade_code, origin, created_at)
            VALUES ('comptable', '2411', 'seed', now()), ('accountant', '2411', 'seed', now());
            """);
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    private async Task<Guid> Posting(
        string title = "Comptable", string country = "CM", string town = "Douala", int? daysAgo = 1, bool residents = false,
        bool remote = false, int visibleDays = 30, string words = "'trade:2411'", string? print = null)
    {
        var id = Guid.CreateVersion7();
        var posted = daysAgo is { } days ? $"'{Today.AddDays(-days):yyyy-MM-dd}'" : "NULL";
        var sheet = $$"""{"title":"{{title}}","company":"Sawa Transit","location":"{{town}}","contractType":"cdi","missions":["Tenir les comptes."],"skills":[],"education":"","experience":"","language":"fr","deadline":null}""";
        await _api.Sql($$"""
            INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, posted_on, visible_until)
            VALUES ('{{id}}', '{{country}}', {{remote}}, {{residents}}, ARRAY[{{words}}, 'town:{{town.ToLowerInvariant()}}'], {{posted}},
                    '{{Today.AddDays(visibleDays):yyyy-MM-dd}}');
            INSERT INTO job_posting_contents (posting_id, sheet, body, added_on)
            VALUES ('{{id}}', '{{sheet.Replace("{", "{{").Replace("}", "}}")}}', 'Corps', '{{Today:yyyy-MM-dd}}');
            INSERT INTO job_posting_fingerprints (fingerprint, posting_id) VALUES ('{{print ?? id.ToString()}}', '{{id}}');
            """);
        return id;
    }

    private Task<int> Obtain(Guid userId, string print) => _api.Sql(
        $"INSERT INTO obtained_postings (user_id, fingerprint, obtained_at) VALUES ('{userId}', '{print}', now())");

    private static object Ask(string job = "Comptable", string town = "", string country = "CM", bool isRemote = false) =>
        new { job, town, countryCode = country, isRemote };

    private Task<JsonElement> Count(string access, object body) =>
        _api.Expect(HttpStatusCode.OK, access, HttpMethod.Post, CountUrl, body);

    private async Task<long> Rows(string from)
    {
        await using var connection = new NpgsqlConnection(_connection);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {from}", connection);
        return (long)(await command.ExecuteScalarAsync(Ct))!;
    }

    private static int Number(JsonElement element, string name) => element.GetProperty(name).GetInt32();

    private static string Prices(JsonElement count) =>
        string.Join(' ', count.GetProperty("prices").EnumerateArray().Select(p => $"{Number(p, "offers")}:{Number(p, "credits")}"));

    private async Task<IReadOnlyList<OpenPosting>> List(Guid userId, int take = 20, string town = "")
    {
        using var scope = _api.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        var criteria = OpenPostingsCriteria.Of(
            new JobSearchQuery("Comptable", town, "CM", "fr", null), ["CM"],
            new Dictionary<string, KnownTradeName> { ["comptable"] = new(["2411"]) }, Today);
        // La liste se lit dans la transaction d'une commande, qui porte le délai.
        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(Ct);
            return await scope.ServiceProvider.GetRequiredService<IOpenPostings>().List(userId, criteria, take, Ct);
        });
    }

    [Fact]
    public async Task UC121_R1_the_count_says_only_numbers_and_takes_no_credit()
    {
        var access = await _api.SignUp();
        for (var n = 0; n < 38; n++)
        {
            await Posting(residents: n < 12, title: n % 2 == 0 ? "Comptable" : "Accountant");
        }

        // Fermée, trop ancienne, d'un autre métier, d'un autre pays : pas comptées.
        await Posting(visibleDays: -1);
        await Posting(daysAgo: 31);
        await Posting(title: "Chauffeur", words: "'trade:8322'");
        await Posting(country: "CI");
        var balance = await _api.Balance(access);

        var count = await Count(access, Ask());

        Assert.Equal((true, 38, 12, "10:5 20:10"), (count.GetProperty("isReady").GetBoolean(), Number(count, "offers"), Number(count, "residentsOnly"), Prices(count)));
        // UC-121 R15 et R1 : aucun titre, employeur, ville ni date de relecture.
        Assert.Equal(
            ["elsewhere", "isReady", "longerPeriod", "offers", "previousSearchId", "prices", "residentsOnly", "wholeCountry"],
            count.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.All(["Comptable", "Sawa", "Douala", "2026-"], secret => Assert.DoesNotContain(secret, count.GetRawText(), StringComparison.OrdinalIgnoreCase));
        Assert.Equal(JsonValueKind.Null, count.GetProperty("previousSearchId").ValueKind);
        Assert.Equal(balance, await _api.Balance(access));
        Assert.Equal((0L, 0L), (await Rows("empty_searches"), await Rows("obtained_postings")));
    }

    [Fact]
    public async Task UC121_R4_nothing_found_says_what_a_wider_search_finds_and_is_noted()
    {
        var access = await _api.SignUp();
        await Posting(town: "Yaoundé");
        await Posting(town: "Kribi", daysAgo: 45);

        var count = await Count(access, Ask(town: "Kribi"));

        Assert.Equal((0, 1, 1, ""), (Number(count, "offers"), Number(count, "wholeCountry"), Number(count, "longerPeriod"), Prices(count)));
        Assert.Equal(1L, await Rows("empty_searches WHERE country_code = 'CM' AND job = 'comptable' AND town = 'kribi'"));
    }

    [Fact]
    public async Task UC121_R9_a_country_that_is_not_ready_says_the_tariff_and_notes_nothing()
    {
        var access = await _api.SignUp();

        var count = await Count(access, Ask(country: "GA"));
        var everywhere = await Count(access, Ask(country: "", isRemote: true));

        Assert.Equal((false, 0, "10:5 20:10"), (count.GetProperty("isReady").GetBoolean(), Number(count, "offers"), Prices(count)));
        Assert.True(everywhere.GetProperty("isReady").GetBoolean());
        Assert.Equal(1L, await Rows("empty_searches"));
    }

    [Fact]
    public async Task UC121_R11_everywhere_counts_only_the_remote_offers_of_the_ready_countries()
    {
        var access = await _api.SignUp();
        await Posting(remote: true);
        await Posting();
        await Posting(remote: true, country: "CI");

        Assert.Equal(1, Number(await Count(access, Ask(country: "", isRemote: true)), "offers"));
    }

    [Fact]
    public async Task UC122_R5_an_account_notes_ten_empty_searches_a_day_at_most()
    {
        var access = await _api.SignUp();

        foreach (var letter in "abcdefghijkl")
        {
            await Count(access, Ask(job: $"Métier {letter}"));
        }

        Assert.Equal(10L, await Rows("empty_searches"));
    }

    [Fact]
    public async Task UC121_the_count_refuses_no_token_a_wrong_body_and_an_address_in_the_job()
    {
        var access = await _api.SignUp();

        using var anonymous = await _api.Send(null, HttpMethod.Post, CountUrl, Ask());
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        await _api.Expect(HttpStatusCode.BadRequest, access, HttpMethod.Post, CountUrl, new { job = "Comptable", town = "", countryCode = "CM", offers = 10 });
        await _api.Refused(HttpStatusCode.UnprocessableEntity, "JOB_SEARCH_INVALID", access, HttpMethod.Post, CountUrl, Ask(job: "699 11 22 33"));
    }

    [Fact]
    public async Task UC121_R14_the_61st_count_of_the_hour_is_refused()
    {
        var access = await _api.SignUp();
        for (var n = 0; n < 60; n++)
        {
            await Count(access, Ask());
        }

        using var refused = await _api.Send(access, HttpMethod.Post, CountUrl, Ask());

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
    }

    [Fact]
    public async Task UC121_a_base_that_does_not_answer_in_2_seconds_is_busy_and_the_slow_read_is_logged_without_its_values()
    {
        var access = await _api.SignUp();
        await using var connection = new NpgsqlConnection(_connection);
        await connection.OpenAsync(Ct);
        await using var transaction = await connection.BeginTransactionAsync(Ct);
        await using (var hold = new NpgsqlCommand("LOCK TABLE job_postings IN ACCESS EXCLUSIVE MODE", connection, transaction))
        {
            await hold.ExecuteNonQueryAsync(Ct);
        }

        await _api.Refused(HttpStatusCode.ServiceUnavailable, "JOB_SEARCH_BUSY", access, HttpMethod.Post, CountUrl, Ask(job: "Grutier", town: "Kribi"));

        var slow = Assert.Single(_logs.Entries, entry => entry.Text.Contains("Requête lente", StringComparison.Ordinal)).Text;
        Assert.Contains("open_postings_count", slow, StringComparison.Ordinal);
        Assert.DoesNotContain("Grutier", slow, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Kribi", slow, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UC121_R12_a_posting_obtained_by_any_of_its_fingerprints_is_neither_counted_nor_given_again()
    {
        var access = await _api.SignUp();
        var userId = await _api.UserId(access);
        var translated = await Posting(print: "francais");
        await _api.Sql($"INSERT INTO job_posting_fingerprints (fingerprint, posting_id) VALUES ('english', '{translated}')");
        var other = await Posting();
        await Obtain(userId, "english");
        var stranger = await _api.SignUp("699999999");

        Assert.Equal(1, Number(await Count(access, Ask()), "offers"));
        Assert.Equal([other], (await List(userId)).Select(p => p.Id));
        Assert.Equal(2, Number(await Count(stranger, Ask()), "offers"));
        var seen = (await List(await _api.UserId(stranger))).Single(p => p.Id == translated);
        Assert.Equal(["english", "francais"], seen.Fingerprints);
    }

    [Fact]
    public async Task UC121_R5_the_list_gives_the_most_recent_first_the_undated_last_and_never_an_empty_contact()
    {
        var userId = await _api.UserId(await _api.SignUp());
        var undated = await Posting(daysAgo: null);
        var older = await Posting(daysAgo: 9);
        var newer = await Posting(daysAgo: 2);
        await _api.Sql($"""
            INSERT INTO job_posting_contacts (posting_id, email, phone) VALUES ('{newer}', NULL, NULL);
            INSERT INTO job_posting_contacts (posting_id, email, phone) VALUES ('{older}', 'rh@exemple.test', NULL);
            """);

        var list = await List(userId);

        Assert.Equal([newer, older, undated], list.Select(p => p.Id));
        Assert.Equal([null, "rh@exemple.test", null], list.Select(p => p.Email));
        Assert.Equal(("Comptable", "Corps"), (list[0].Sheet.Title, list[0].Body));
        Assert.Equal([newer, older], (await List(userId, take: 2)).Select(p => p.Id));
    }

    [Fact]
    public async Task UC113_R8_the_address_is_the_one_of_the_original_page_else_of_the_most_recent_copy()
    {
        var userId = await _api.UserId(await _api.SignUp());
        var original = await Posting(daysAgo: 1);
        var copied = await Posting(daysAgo: 2);
        var source = Guid.CreateVersion7();
        await _api.Sql($"""
            INSERT INTO job_sources (id, country_code, name, category, site_url, site_key, version)
            VALUES ('{source}', 'CM', 'S', '', 'https://s.test', 's.test', 1);
            """);
        async Task Page(Guid posting, string url, string? reason, string night)
        {
            var page = Guid.CreateVersion7();
            var written = reason is null ? "NULL" : $"'{reason}'";
            await _api.Sql($"""
                INSERT INTO source_pages (id, source_id, url, list_hash, first_seen_on, last_seen_on)
                VALUES ('{page}', '{source}', '{url}', 'h', '{night}', '{night}');
                INSERT INTO source_page_readings (page_id, night, list_hash, outcome, reason, posting_id)
                VALUES ('{page}', '{night}', 'h', 'kept', {written}, '{posting}');
                """);
        }

        await Page(original, "https://s.test/origine", null, "2026-12-20");
        await Page(original, "https://s.test/copie-recente", "copy", "2026-12-24");
        await Page(copied, "https://s.test/vieille-copie", "copy", "2026-12-20");
        await Page(copied, "https://s.test/nouvelle-copie", "copy", "2026-12-23");

        Assert.Equal(["https://s.test/origine", "https://s.test/nouvelle-copie"], (await List(userId)).Select(p => p.Url));
    }
}