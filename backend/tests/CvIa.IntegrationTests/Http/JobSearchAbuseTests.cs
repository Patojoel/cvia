using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Text.Json;

#pragma warning disable EF1002, CA1861, CA2100
using CvIa.Application.Cv.Ports;
using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Cv.Assistant;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace CvIa.IntegrationTests.Http;

public sealed class JobSearchAbuseTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Url = "/api/v1/me/job-searches";

    private static readonly DateOnly Today = new(2026, 12, 25);

    private static readonly string[] Missions = ["Tenir les comptes."];

    private readonly CapturedLogs _logs = new();
    private CandidateApi _api = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static void Say(string line) => TestContext.Current.TestOutputHelper?.WriteLine(line);

    public async ValueTask InitializeAsync()
    {
        _api = await CandidateApi.Start(
            postgres, new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero),
            services =>
            {
                services.Replace(ServiceDescriptor.Singleton<ILoggerFactory>(_ => new LoggerFactory([_logs])));
                services.RemoveAll<ICvAssistant>();
                services.AddSingleton(_ => HookedAssistant.Around(new ScriptedCvAssistant()));
            },
            settings: new Dictionary<string, string> { ["RateLimiting:JobSearchesPerUserPerHour"] = "1000" });
        await _api.Sql("""
            UPDATE prepared_countries SET ready_since = now() WHERE country_code = 'CM';
            INSERT INTO trades (code, name_fr, name_en) VALUES ('2411', 'Comptable', 'Accountant');
            INSERT INTO trade_names (name_key, trade_code, origin, created_at) VALUES ('comptable', '2411', 'seed', now());
            """);
        await _api.Factory.Services.GetRequiredService<IProviderBudgetRefresh>().Refresh(Ct);
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task A_storm_of_mixed_purchases_never_pays_twice_nor_gives_for_free()
    {
        var access = await Buyer(credits: 12);
        await Postings(100);
        var random = new Random(7);
        var demands = Enumerable.Range(0, 9).Select(_ => (Id: Guid.CreateVersion7(), Offers: random.Next(1, 8))).ToList();
        // Chaque demande part 4 fois : même clé, autre clé, autre nombre, « ailleurs ».
        var calls = demands.SelectMany(d => new[]
        {
            Buy(access, d.Id, d.Offers), Buy(access, d.Id, d.Offers), Buy(access, d.Id, d.Offers, key: $"autre-{d.Id}"),
            Buy(access, d.Id, d.Offers + 1),
        }).ToList();

        var answers = await Task.WhenAll(calls);

        Say(string.Join(" ", answers.GroupBy(a => (int)a.StatusCode).Select(g => $"{g.Key}x{g.Count()}")));
        Assert.DoesNotContain(answers, a => (int)a.StatusCode >= 500 && a.StatusCode != HttpStatusCode.ServiceUnavailable);
        await Consistent(access, start: 12);
    }

    [Fact]
    public async Task Another_writer_of_the_balance_never_breaks_a_purchase()
    {
        var access = await Buyer(credits: 40);
        var userId = await _api.UserId(access);
        await Postings(60);
        using var stop = new CancellationTokenSource();
        var writer = Task.Run(async () =>
        {
            while (!stop.IsCancellationRequested)
            {
                await _api.Sql($"UPDATE credit_balances SET version = version + 1 WHERE user_id = '{userId}'");
            }
        }, Ct);

        var statuses = new List<int>();
        for (var n = 0; n < 9; n++)
        {
            using var answer = await Buy(access, Guid.CreateVersion7(), 3);
            statuses.Add((int)answer.StatusCode);
        }

        await stop.CancelAsync();
        await writer;
        Say(string.Join(" ", statuses));
        Assert.DoesNotContain(500, statuses);
        await Consistent(access, start: 40);
    }

    [Fact]
    public async Task The_same_key_does_not_buy_two_provider_searches()
    {
        var access = await Buyer(credits: 20);
        using var first = await Elsewhere(access, Guid.CreateVersion7(), "Comptable", key: "cle");
        using var second = await Elsewhere(access, Guid.CreateVersion7(), "Vendeur", key: "cle");
        Say($"{(int)first.StatusCode} {(int)second.StatusCode} {(await CandidateApi.Body(second)).GetRawText()}");

        Assert.Equal((HttpStatusCode.Accepted, HttpStatusCode.Conflict), (first.StatusCode, second.StatusCode));
        Assert.Equal(15, await _api.Balance(access));
        Assert.Equal(1, await Rows("job_searches"));
    }

    [Fact]
    public async Task A_key_of_a_provider_search_is_not_taken_for_a_purchase_or_a_ranking()
    {
        var access = await Buyer(credits: 20);
        await Postings(5);
        var id = Guid.CreateVersion7();
        using var bought = await Buy(access, id, 2, key: "achat");
        using var elsewhere = await Elsewhere(access, Guid.CreateVersion7(), "Vendeur", key: "achat");
        using var other = await Elsewhere(access, Guid.CreateVersion7(), "Vendeur", key: "ailleurs");
        using var ranking = await _api.Send(access, HttpMethod.Post, $"{Url}/{id}/ranking", key: "ailleurs");
        using var purchase = await Buy(access, Guid.CreateVersion7(), 2, key: "ailleurs");
        Say($"{(int)bought.StatusCode} {(int)elsewhere.StatusCode} {(int)other.StatusCode} {(int)ranking.StatusCode} {(int)purchase.StatusCode}");

        Assert.Equal(
            [201, 409, 202, 409, 409],
            new[] { bought, elsewhere, other, ranking, purchase }.Select(a => (int)a.StatusCode));
        Assert.Equal(20 - 1 - 5, await _api.Balance(access));
    }

    [Fact]
    public async Task The_daily_limit_is_shared_with_the_provider_path_even_at_once()
    {
        var access = await Buyer(credits: 60);
        await Postings(60);
        for (var n = 0; n < 8; n++)
        {
            using var bought = await Buy(access, Guid.CreateVersion7(), 1);
            Assert.Equal(HttpStatusCode.Created, bought.StatusCode);
        }

        var answers = await Task.WhenAll(
            Buy(access, Guid.CreateVersion7(), 1), Elsewhere(access, Guid.CreateVersion7(), "Vendeur"),
            Buy(access, Guid.CreateVersion7(), 1), Elsewhere(access, Guid.CreateVersion7(), "Macon"),
            Buy(access, Guid.CreateVersion7(), 1));

        Say(string.Join(" ", answers.Select(a => (int)a.StatusCode)));
        Assert.Equal(2, answers.Count(a => a.IsSuccessStatusCode));
        Assert.Equal(10, await Rows("job_searches"));
    }

    [Fact]
    public async Task Three_hundred_offers_in_a_month_hold_through_the_provider_path()
    {
        var access = await Buyer(credits: 60);
        var userId = await _api.UserId(access);
        await OldOffers(userId, 299);
        await Postings(3);

        using var elsewhere = await Elsewhere(access, Guid.CreateVersion7(), "Vendeur", offers: 20);
        Say($"ailleurs, 299 déjà données, 20 demandées : {(int)elsewhere.StatusCode}");
        using var ours = await Buy(access, Guid.CreateVersion7(), 3);
        Say($"notre base ensuite : {(int)ours.StatusCode}");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, elsewhere.StatusCode);
    }

    [Fact]
    public async Task An_offer_found_elsewhere_is_not_sold_again_from_our_base()
    {
        var access = await Buyer(credits: 60);
        var search = Guid.CreateVersion7();
        using var elsewhere = await Elsewhere(access, search, "Comptable");
        Assert.Equal(HttpStatusCode.Accepted, elsewhere.StatusCode);
        await _api.RunJobs();
        var found = await _api.Read(access, $"{Url}/{search}");
        Say($"ailleurs : {found.GetProperty("status")}, {found.GetProperty("offers").GetArrayLength()} offres, {found.GetProperty("price")} crédits");
        // La même annonce est dans notre base, avec l'empreinte que la nuit calcule.
        var row = await _api.Db(db => db.Database.SqlQuery<string>(
            $"""SELECT r.posting::text AS "Value" FROM job_search_results r WHERE r.posting->>'title' = 'Comptable' LIMIT 1""").SingleAsync(Ct));
        var posting = JsonDocument.Parse(row).RootElement;
        string Text(string name) => posting.GetProperty(name).GetString()!;
        await Posting(Text("title"), Text("company"), Text("location"), "Corps", null, null, null,
            print: CvIa.Domain.JobCatalog.PostingFingerprint.Of("CM", Text("title"), Text("company"), Text("location"), Text("text")));
        var before = await _api.Balance(access);

        using var again = await Buy(access, Guid.CreateVersion7(), 1);
        Say($"achat dans notre base : {(int)again.StatusCode}, solde {before} -> {await _api.Balance(access)}");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, again.StatusCode);
    }

    [Fact]
    public async Task An_empty_id_and_foreign_cv_are_refused_cleanly()
    {
        var access = await Buyer(credits: 20);
        var stranger = await Buyer(credits: 20, number: "612345679");
        await Postings(3);
        var strangerId = await _api.UserId(stranger);
        var cv = Guid.CreateVersion7();
        using var foreign = await _api.Send(
            access, HttpMethod.Post, Url,
            new { id = Guid.CreateVersion7(), job = "Comptable", town = "", countryCode = "CM", offers = 2, language = "fr", tailoredCvId = cv }, "cv");
        using var empty = await Buy(access, Guid.Empty, 2);
        Say($"CV inconnu {(int)foreign.StatusCode} ; id vide {(int)empty.StatusCode} {(await CandidateApi.Body(empty)).GetRawText()} ; {strangerId != Guid.Empty}");

        Assert.Equal(20, await _api.Balance(access));
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.True((int)empty.StatusCode < 500, $"{(int)empty.StatusCode}");
    }

    [Fact]
    public async Task A_hostile_address_or_a_hidden_one_is_nowhere()
    {
        var access = await Buyer(credits: 20);
        string[] hostile =
        [
            "javascript:alert(1)//PIEGE", "http://sawa.test/PIEGE", "https://192.168.1.1/PIEGE", "https://169.254.169.254/PIEGE",
            "https://localhost/PIEGE", "https://box.lan/PIEGE",
        ];
        foreach (var url in hostile)
        {
            await Posting("Comptable", $"Court {url.Length}", "Douala", "Appelez-nous.", url, null, null);
        }

        await Posting("Comptable", "Longue avec contact", "Douala", new string('a', 400), "https://sawa.test/CACHEE", "rh@sawa.test", null);
        await Posting("Comptable", "Longue sans contact", "Douala", new string('b', 400), "https://sawa.test/VOULUE", null, null);
        var id = Guid.CreateVersion7();
        using var bought = await Buy(access, id, 20);
        Assert.Equal(HttpStatusCode.Created, bought.StatusCode);
        var search = await CandidateApi.Body(bought);
        await _api.RunJobs();
        var seen = new List<string> { search.GetRawText(), (await _api.Read(access, $"{Url}/{id}")).GetRawText(), (await _api.Read(access, Url)).GetRawText() };
        foreach (var offer in search.GetProperty("offers").EnumerateArray())
        {
            var opened = await _api.Expect(
                HttpStatusCode.Created, access, HttpMethod.Post, $"{Url}/{id}/results/{offer.GetProperty("id").GetGuid()}/offer");
            seen.Add(opened.GetRawText());
            seen.Add((await _api.Read(access, $"/api/v1/me/job-offers/{offer.GetProperty("id").GetGuid()}")).GetRawText());
        }

        seen.Add((await _api.Read(access, "/api/v1/me/offers")).GetRawText());
        var all = string.Join('\n', seen);
        Say($"8 offres ouvertes ; VOULUE vue {all.Contains("VOULUE", StringComparison.Ordinal)}");

        Assert.DoesNotContain("PIEGE", all, StringComparison.Ordinal);
        Assert.DoesNotContain("CACHEE", all, StringComparison.Ordinal);
        Assert.Contains("VOULUE", all, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Refusals_say_nothing_of_an_unpaid_posting()
    {
        var access = await Buyer(credits: 0);
        await Posting("Comptable", "Employeur Secret", "Kribi", new string('a', 400), "https://secret.test/x", "secret@sawa.test", "699123456");
        var before = _logs.Entries.Count;
        using var poor = await Buy(access, Guid.CreateVersion7(), 1);
        using var count = await _api.Send(
            access, HttpMethod.Post, $"{Url}/count", new { job = "Comptable", town = "", countryCode = "CM", isRemote = false });
        var said = (await CandidateApi.Body(poor)).GetRawText() + (await CandidateApi.Body(count)).GetRawText();
        var logged = string.Join('\n', _logs.Entries.Skip(before).Select(e => e.Text));
        Say(said);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, poor.StatusCode);
        foreach (var secret in new[] { "Secret", "Kribi", "secret", "699123456" })
        {
            Assert.DoesNotContain(secret, said, StringComparison.Ordinal);
            Assert.DoesNotContain(secret, logged, StringComparison.Ordinal);
        }

        Assert.Equal((0, 0, 0), (await Rows("job_searches"), await Rows("obtained_postings"), await Rows("ai_jobs")));
    }

    [Fact]
    public async Task A_ranking_cannot_be_started_without_end()
    {
        var access = await Buyer(credits: 20);
        await Postings(4);
        var id = Guid.CreateVersion7();
        var assistant = Assistant;
        assistant.OnRank = () => throw new CvIa.Domain.Ai.Errors.AiOutputRejected();
        using var bought = await Buy(access, id, 4);
        Assert.Equal(HttpStatusCode.Created, bought.StatusCode);
        var statuses = new List<int>();
        for (var round = 0; round < 6; round++)
        {
            await _api.RunJobs();
            _api.Time.Advance(TimeSpan.FromSeconds(5));
            var asked = await Task.WhenAll(Enumerable.Range(0, 5).Select(n =>
                _api.Send(access, HttpMethod.Post, $"{Url}/{id}/ranking", key: $"tri-{round}-{n}")));
            statuses.AddRange(asked.Select(a => (int)a.StatusCode));
        }

        Say($"{string.Join(" ", statuses)} ; appels à l'IA : {assistant.Ranks}");
        Assert.Equal(3, statuses.Count(s => s == 202));
        Assert.Equal(4, await Rows("job_search_tasks"));
        Assert.True(assistant.Ranks <= 8, $"{assistant.Ranks} appels");
    }

    [Fact]
    public async Task Reasons_that_quote_the_cv_do_not_outlive_it()
    {
        var access = await Buyer(credits: 20);
        await Postings(2);
        var id = Guid.CreateVersion7();
        using var bought = await Buy(access, id, 2);
        // Le candidat supprime son CV pendant que l'assistant répond.
        Assistant.OnRank = () =>
        {
            using var deleted = _api.Send(access, HttpMethod.Delete, "/api/v1/me/cv").GetAwaiter().GetResult();
            Say($"suppression du CV : {(int)deleted.StatusCode}");
            _api.Relay().GetAwaiter().GetResult();
        };
        await _api.RunJobs();

        var search = await _api.Read(access, $"{Url}/{id}");
        var reasons = search.GetProperty("offers").EnumerateArray().Select(o => o.GetProperty("reason").GetString()).ToList();
        Say($"{search.GetProperty("ranking")} : {string.Join(" | ", reasons)}");
        Assert.All(reasons, reason => Assert.Equal("", reason));
    }

    [Fact]
    public async Task Reading_a_search_without_end_is_slowed_down()
    {
        var access = await Buyer(credits: 20);
        await Posting("Comptable", "Sawa", "Douala", new string('é', 15_000), "https://sawa.test/1", "rh@sawa.test", null);
        var id = Guid.CreateVersion7();
        using var bought = await Buy(access, id, 1);

        var answers = await Task.WhenAll(Enumerable.Range(0, 200).Select(_ => _api.Send(access, HttpMethod.Get, $"{Url}/{id}")));

        Assert.Contains(answers, a => a.StatusCode == HttpStatusCode.OK);
        Assert.Contains(answers, a => a.StatusCode == HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Sixty_purchases_at_once_by_one_account()
    {
        var access = await Buyer(credits: 100);
        await Postings(200);
        var watch = Stopwatch.StartNew();
        var answers = await Task.WhenAll(Enumerable.Range(0, 60).Select(_ => Buy(access, Guid.CreateVersion7(), 20)));
        watch.Stop();
        Say($"{watch.ElapsedMilliseconds} ms ; " + string.Join(" ", answers.GroupBy(a => (int)a.StatusCode).Select(g => $"{g.Key}x{g.Count()}")));
        Assert.DoesNotContain(answers, a => a.StatusCode == HttpStatusCode.InternalServerError);
        await Consistent(access, start: 100);
    }

    [Fact]
    public async Task A_connection_cut_between_the_debit_and_the_offers_pays_once()
    {
        var access = await Buyer(credits: 20);
        await Postings(10);
        // La première écriture des offres coupe sa propre connexion ; la seconde passe.
        await _api.Sql("""
            CREATE SEQUENCE audit_cuts;
            CREATE FUNCTION audit_cut() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF nextval('audit_cuts') = 1 THEN PERFORM pg_terminate_backend(pg_backend_pid()); END IF;
                RETURN NEW;
            END $$;
            CREATE TRIGGER audit_cut BEFORE INSERT ON job_search_results FOR EACH ROW EXECUTE FUNCTION audit_cut();
            """);
        using var answer = await Buy(access, Guid.CreateVersion7(), 4);
        Say($"coupure : {(int)answer.StatusCode}");
        await Consistent(access, start: 20);
        Assert.Equal(answer.IsSuccessStatusCode ? 18 : 20, await _api.Balance(access));
    }

    [Fact]
    public async Task A_write_that_always_fails_takes_nothing()
    {
        var access = await Buyer(credits: 20);
        await Postings(10);
        await _api.Sql("""
            CREATE FUNCTION audit_fail() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'panne SECRETE'; END $$;
            CREATE TRIGGER audit_fail BEFORE INSERT ON job_search_tasks FOR EACH ROW EXECUTE FUNCTION audit_fail();
            """);
        using var answer = await Buy(access, Guid.CreateVersion7(), 4);
        var said = (await CandidateApi.Body(answer)).GetRawText();
        Say($"panne : {(int)answer.StatusCode} {said}");
        Assert.DoesNotContain("SECRETE", said, StringComparison.Ordinal);
        Assert.Equal(20, await _api.Balance(access));
        await Consistent(access, start: 20);
    }

    [Fact]
    public async Task A_held_lock_answers_busy_and_takes_nothing()
    {
        var access = await Buyer(credits: 20);
        var userId = await _api.UserId(access);
        await Postings(10);
        await using var other = new Npgsql.NpgsqlConnection(await _api.Db(db => Task.FromResult(db.Database.GetConnectionString()!)));
        await other.OpenAsync(Ct);
        await using (var hold = new Npgsql.NpgsqlCommand($"SELECT pg_advisory_lock(hashtextextended('job-search:{userId}', 0))", other))
        {
            await hold.ExecuteNonQueryAsync(Ct);
        }

        var watch = Stopwatch.StartNew();
        using var answer = await Buy(access, Guid.CreateVersion7(), 4);
        Say($"verrou retenu : {(int)answer.StatusCode} en {watch.ElapsedMilliseconds} ms");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, answer.StatusCode);
        Assert.Equal(20, await _api.Balance(access));
    }

    [Fact]
    public async Task Sixty_accounts_buying_and_counting_at_once()
    {
        await Postings(400);
        await _api.Sql("""
            INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, posted_on, visible_until)
            SELECT gen_random_uuid(), 'CM', false, false, ARRAY['trade:' || (n % 300)], '2026-12-20', '2027-01-20' FROM generate_series(1, 30000) n;
            ANALYZE job_postings;
            """);
        var first = await Buyer(credits: 20);
        var userId = await _api.UserId(first);
        var tokens = new List<string>();
        for (var n = 0; n < 60; n++)
        {
            var id = Guid.CreateVersion7();
            await CopyAccount(userId, id, n);
            tokens.Add($"cvia_at={CvIaApiFactory.CreateToken(id, now: _api.Time.GetUtcNow())}");
        }

        var watch = Stopwatch.StartNew();
        var answers = await Task.WhenAll(tokens.SelectMany(token => new[]
        {
            Timed(() => Buy(token, Guid.CreateVersion7(), 20)),
            Timed(() => _api.Send(token, HttpMethod.Post, $"{Url}/count", new { job = "Comptable", town = "", countryCode = "CM", isRemote = false })),
        }));
        watch.Stop();
        var times = answers.Select(a => a.Milliseconds).Order().ToList();
        Say($"60 achats et 60 comptes : {watch.ElapsedMilliseconds} ms en tout, médiane {times[60]} ms, pire {times[^1]} ms ; "
            + string.Join(" ", answers.GroupBy(a => a.Status).Select(g => $"{g.Key}x{g.Count()}")));
        // 503 : la lecture coupée après 2 secondes sur une machine chargée. Rien n'est alors débité.
        Assert.All(answers, a => Assert.True(a.Status is 200 or 201 or 503, $"{a.Status}"));
        Assert.Contains(answers, a => a.Status == 201);
        var wrong = await _api.Db(db => db.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM credit_balances b
            LEFT JOIN (SELECT user_id, count(*) AS n FROM job_search_results GROUP BY user_id) r ON r.user_id = b.user_id
            WHERE b.available <> 20 - (coalesce(r.n, 0) + 1) / 2
            """).SingleAsync(Ct));
        Assert.Equal(0, wrong);
    }

    [Fact]
    public async Task The_archive_and_the_deletion_stay_in_the_account()
    {
        var owner = await Buyer(credits: 20);
        var stranger = await Buyer(credits: 20, number: "612345679");
        await Posting("Comptable", "Employeur Du Voisin", "Kribi", new string('a', 400), "https://sawa.test/x", "voisin@sawa.test", null);
        using var bought = await Buy(owner, Guid.CreateVersion7(), 1);
        Assert.Equal(HttpStatusCode.Created, bought.StatusCode);
        var id = (await CandidateApi.Body(bought)).GetProperty("id").GetGuid();
        using var mine = await _api.Send(stranger, HttpMethod.Get, "/api/v1/me/data-export");
        using var theirs = await _api.Send(owner, HttpMethod.Get, "/api/v1/me/data-export");
        Say($"export : {(int)mine.StatusCode} {(int)theirs.StatusCode}");
        var before = await Task.WhenAll(new[] { $"{Url}/{id}", Url, "/api/v1/me/offers" }.Select(async url =>
        {
            using var read = await _api.Send(stranger, HttpMethod.Get, url);
            return $"{(int)read.StatusCode} {await read.Content.ReadAsStringAsync(Ct)}";
        }));
        Say(string.Join('\n', before));
        Assert.All(before, text => Assert.DoesNotContain("Voisin", text, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task An_offer_bought_from_our_base_is_not_sold_again_elsewhere()
    {
        var access = await Buyer(credits: 60);
        // L'annonce que la recherche ailleurs trouvera, chez nous à une autre adresse.
        await Posting("Comptable", "Groupe Exemple", "Douala", new string('a', 400), "https://autre-site.test/1", "rh@sawa.test", null,
            print: CvIa.Domain.JobCatalog.PostingFingerprint.Of("CM", "Comptable", "Groupe Exemple", "Douala", new string('a', 400)));
        using var ours = await Buy(access, Guid.CreateVersion7(), 1);
        Assert.Equal(HttpStatusCode.Created, ours.StatusCode);
        var search = Guid.CreateVersion7();
        using var elsewhere = await Elsewhere(access, search, "Comptable");
        await _api.RunJobs();
        var found = await _api.Read(access, $"{Url}/{search}");
        var titles = found.GetProperty("offers").EnumerateArray()
            .Select(o => $"{o.GetProperty("title")} / {o.GetProperty("company")} / {o.GetProperty("location")}").ToList();
        Say($"{found.GetProperty("price")} crédits : {string.Join(" | ", titles)}");
        Assert.DoesNotContain("Comptable / Groupe Exemple / Douala", titles);
    }

    [Fact]
    public async Task Thirty_openings_at_once_keep_the_daily_limit()
    {
        var access = await Buyer(credits: 60);
        await Postings(30);
        var ids = new List<(Guid Search, Guid Offer)>();
        for (var n = 0; n < 2; n++)
        {
            var id = Guid.CreateVersion7();
            using var bought = await Buy(access, id, 15);
            ids.AddRange((await CandidateApi.Body(bought)).GetProperty("offers").EnumerateArray().Select(o => (id, o.GetProperty("id").GetGuid())));
        }

        var answers = await Task.WhenAll(ids.Select(i => _api.Send(access, HttpMethod.Post, $"{Url}/{i.Search}/results/{i.Offer}/offer")));
        Say(string.Join(" ", answers.GroupBy(a => (int)a.StatusCode).Select(g => $"{g.Key}x{g.Count()}")) + $" ; tâches IA de lecture : {await Rows("ai_jobs WHERE kind = 'offer.read'")}");
        Assert.True(answers.Count(a => a.IsSuccessStatusCode) <= 20);
    }

    [Fact]
    public async Task The_archive_of_a_stranger_has_nothing_of_the_owner()
    {
        var owner = await Buyer(credits: 20);
        var stranger = await Buyer(credits: 20, number: "612345679");
        await Posting("Comptable", "Employeur Du Voisin", "Kribi", new string('a', 400), "https://sawa.test/x", "voisin@sawa.test", null);
        using var bought = await Buy(owner, Guid.CreateVersion7(), 1);
        await _api.RunJobs();
        var texts = new List<string>();
        foreach (var access in new[] { owner, stranger })
        {
            using var export = await _api.Send(access, HttpMethod.Get, "/api/v1/me/data-export");
            var bytes = await export.Content.ReadAsByteArrayAsync(Ct);
            Say($"{(int)export.StatusCode} {export.Content.Headers.ContentType} {bytes.Length} octets");
            using var zip = new System.IO.Compression.ZipArchive(new MemoryStream(bytes));
            var text = "";
            foreach (var entry in zip.Entries)
            {
                using var reader = new StreamReader(await entry.OpenAsync(Ct));
                text += await reader.ReadToEndAsync(Ct);
            }

            texts.Add(text);
        }

        Say($"propriétaire : {texts[0].Contains("Employeur Du Voisin", StringComparison.Ordinal)}, inconnu : {texts[1].Contains("Employeur Du Voisin", StringComparison.Ordinal)}");
        Assert.Contains("Employeur Du Voisin", texts[0], StringComparison.Ordinal);
        Assert.DoesNotContain("Voisin", texts[1], StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain((await _api.UserId(owner)).ToString(), texts[1], StringComparison.Ordinal);
    }

    private static async Task<(int Status, long Milliseconds)> Timed(Func<Task<HttpResponseMessage>> call)
    {
        var watch = Stopwatch.StartNew();
        using var answer = await call();
        return ((int)answer.StatusCode, watch.ElapsedMilliseconds);
    }

    // Le même compte sous un autre id : la ligne, son solde et son CV.
    private async Task CopyAccount(Guid from, Guid to, int n)
    {
        foreach (var (table, key) in new[] { ("users", "id"), ("credit_balances", "user_id"), ("global_cvs", "user_id") })
        {
            var changes = table switch
            {
                "global_cvs" => $"jsonb_build_object('user_id', '{to}', 'id', '{Guid.CreateVersion7()}')",
                "users" => $"jsonb_build_object('id', '{to}') || CASE WHEN to_jsonb(t) ? 'phone_number' THEN jsonb_build_object('phone_number', '+2376990{n:00000}') ELSE '{{}}'::jsonb END",
                _ => $"jsonb_build_object('user_id', '{to}')",
            };
            await _api.Db(async db =>
            {
                await using var connection = new Npgsql.NpgsqlConnection(db.Database.GetConnectionString());
                await connection.OpenAsync(Ct);
                await using var command = new Npgsql.NpgsqlCommand(
                    $"INSERT INTO {table} SELECT (jsonb_populate_record(NULL::{table}, to_jsonb(t) || {changes})).* FROM {table} t WHERE t.{key} = '{from}'", connection);
                return await command.ExecuteNonQueryAsync(Ct);
            });
        }
    }

    /// <summary>Débits, offres, empreintes et tâches disent la même chose, et rien n'est donné deux fois.</summary>
    private async Task Consistent(string access, int start)
    {
        var row = await _api.Db(db => db.Database.SqlQuery<string>($"""
            SELECT concat_ws(' ',
                (SELECT available FROM credit_balances),
                (SELECT coalesce(-sum(amount), 0) FROM credit_entries WHERE kind = 'debit'),
                (SELECT coalesce(sum((n + 1) / 2), 0) FROM (SELECT count(*) AS n FROM job_search_results GROUP BY search_id) c),
                (SELECT count(*) FROM job_search_results),
                (SELECT count(*) FROM obtained_postings WHERE fingerprint NOT LIKE 'copy:%'),
                (SELECT count(DISTINCT posting->>'company') FROM job_search_results),
                (SELECT count(*) FROM job_searches),
                (SELECT count(*) FROM job_search_tasks WHERE purpose = 'rank')) AS "Value"
            """).SingleAsync(Ct));
        Say($"solde, débité, prix, offres, empreintes, distinctes, recherches, tris : {row}");
        var n = row.Split(' ').Select(long.Parse).ToArray();
        Assert.True(n[0] >= 0);
        Assert.Equal(start - n[1], n[0]);
        Assert.Equal(n[2], n[1]);
        Assert.Equal(n[3], n[5]);
        Assert.Equal(n[3], n[4]);
        Assert.Equal(n[6], n[7]);
        Assert.Equal(n[0], await _api.Balance(access));
    }

    private HookedAssistant Assistant => (HookedAssistant)_api.Factory.Services.GetRequiredService<ICvAssistant>();

    private async Task<int> Rows(string table) => await _api.Db(db =>
        db.Database.SqlQueryRaw<int>($"SELECT count(*)::int AS \"Value\" FROM {table}").SingleAsync(Ct));

    private Task<HttpResponseMessage> Buy(string access, Guid id, int offers, string? key = null) => _api.Send(
        access, HttpMethod.Post, Url, new { id, job = "Comptable", town = "", countryCode = "CM", offers, language = "fr" }, key ?? $"cle-{id}");

    private Task<HttpResponseMessage> Elsewhere(string access, Guid id, string job, string? key = null, int offers = 10) => _api.Send(
        access, HttpMethod.Post, Url, new { id, job, town = "", countryCode = "CM", offers, language = "fr", isElsewhere = true }, key ?? $"cle-{id}");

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
            await Posting("Comptable", $"Sawa {n}", "Douala", "Corps", null, null, null);
        }
    }

    private async Task Posting(
        string title, string company, string location, string body, string? url, string? email, string? phone, string? print = null)
    {
        var (id, source, page) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        var sheet = JsonSerializer.Serialize(
            new
            {
                title,
                company,
                location,
                contractType = "cdi",
                missions = Missions,
                skills = Array.Empty<string>(),
                education = "",
                experience = "",
                language = "fr",
                deadline = (string?)null,
            }, JsonSerializerOptions.Web);
        static string Q(string? text) => text is null ? "NULL" : $"'{text.Replace("'", "''", StringComparison.Ordinal).Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal)}'";
        await _api.Sql($"""
            INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, posted_on, visible_until)
            VALUES ('{id}', 'CM', false, false, ARRAY['trade:2411'], '{Today.AddDays(-1):yyyy-MM-dd}', '{Today.AddDays(30):yyyy-MM-dd}');
            INSERT INTO job_posting_contents (posting_id, sheet, body, added_on) VALUES ('{id}', {Q(sheet)}, {Q(body)}, '{Today:yyyy-MM-dd}');
            INSERT INTO job_posting_fingerprints (fingerprint, posting_id) VALUES ({Q(print ?? id.ToString())}, '{id}');
            """);
        if (email is not null || phone is not null)
        {
            await _api.Sql($"INSERT INTO job_posting_contacts (posting_id, email, phone) VALUES ('{id}', {Q(email)}, {Q(phone)});");
        }

        if (url is not null)
        {
            await _api.Sql($"""
                INSERT INTO job_sources (id, country_code, name, category, site_url, site_key, version)
                VALUES ('{source}', 'CM', 'Essai', '', 'https://{source}.test/', '{source}.test', 1);
                INSERT INTO source_pages (id, source_id, url, list_hash, first_seen_on, last_seen_on)
                VALUES ('{page}', '{source}', {Q(url)}, 'h', '{Today:yyyy-MM-dd}', '{Today:yyyy-MM-dd}');
                INSERT INTO source_page_readings (page_id, night, list_hash, outcome, reason, posting_id)
                VALUES ('{page}', '{Today:yyyy-MM-dd}', 'h', 'kept', NULL, '{id}');
                """);
        }
    }

    // Des offres reçues il y a 10 jours.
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

    public class HookedAssistant : DispatchProxy
    {
        private ICvAssistant _inner = null!;

        public Action? OnRank { get; set; }

        public int Ranks { get; private set; }

        public static ICvAssistant Around(ICvAssistant inner)
        {
            var proxy = Create<ICvAssistant, HookedAssistant>();
            ((HookedAssistant)(object)proxy)._inner = inner;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod!.Name == nameof(ICvAssistant.RankOffers))
            {
                Ranks++;
                OnRank?.Invoke();
            }

            return targetMethod.Invoke(_inner, args);
        }
    }
}