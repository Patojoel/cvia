using System.Net;
using System.Text;
using System.Text.Json;

using CvIa.Application.Cv;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Identity.Ports;
using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.Cv;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Infrastructure.Ai.Jobs;
using CvIa.Infrastructure.Cv.Assistant;
using CvIa.Infrastructure.Cv.Persistence;
using CvIa.Infrastructure.Identity.Persistence;
using CvIa.Infrastructure.JobApplications;
using CvIa.Infrastructure.JobSearches.Providers;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// UC-096 et UC-112 en E2E : chercher des offres, les lire rangées, ne payer que ce qui est trouvé, en ouvrir une. Fournisseur et assistant scriptés, sans réseau ; le worker
/// est arrêté : le test lance lui-même ses tours.
/// </summary>
public sealed class JobSearchesTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    private static readonly CvDocument GlobalCv = CvDocument.Empty with
    {
        Identity = new CvIdentity("Awa Ngono", "Assistante", "Douala", "699000000", ""),
        Experiences = [new CvExperience("Aide-comptable", "Sotraco", "Douala", "2021-01", "", ["Saisie des factures sur Sage"])],
        Skills = ["Sage", "Excel"],
    };

    private readonly RecordingOtpSender _otp = new();
    private readonly FakeTimeProvider _time = new(Start);
    private SwitchableProvider _provider = null!;
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        var connectionString = await postgres.CreateMigratedDatabase();
        _provider = new SwitchableProvider(new ScriptedJobSearchProvider(_time));
        _factory = new CvIaApiFactory(connectionString, configureServices: services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_otp);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_time);
            services.RemoveAll<IHostedService>();
            services.RemoveAll<ICvAssistant>();
            services.AddSingleton(_ => InterruptibleCvAssistant.Around(new ScriptedCvAssistant()));
            services.RemoveAll<IJobSearchProvider>();
            services.AddSingleton<IJobSearchProvider>(_provider);
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task UC112_R2_a_search_ranks_its_offers_and_only_takes_the_price_of_what_it_found()
    {
        var access = await SignUpWithGlobalCv();
        var balance = await Balance(access);
        var id = Guid.CreateVersion7();

        using var asked = await Search(access, id, "Aide-comptable", "Douala");
        Assert.Equal(HttpStatusCode.Accepted, asked.StatusCode);
        Assert.Equal($"/api/v1/me/job-searches/{id}", asked.Headers.Location!.ToString());
        Assert.Equal(balance - 5, await Balance(access));
        var searching = await Read(access, id);
        Assert.Equal(("searching", 5, 0), (Text(searching, "status"), Number(searching, "price"), Number(searching, "refundedCredits")));

        Assert.Equal(1, await RunJobs());

        var search = await Read(access, id);
        Assert.Equal("ready", search.GetProperty("status").GetString());
        Assert.Equal(("Aide-comptable", "Douala", "CM"), (Text(search, "job"), Text(search, "town"), Text(search, "countryCode")));
        var offers = search.GetProperty("offers").EnumerateArray().ToList();
        // R5 : le doublon est regroupé ; R6 : le même métier d'abord, puis la compétence commune, puis le reste.
        Assert.Equal(["Aide-comptable", "Agent administratif", "Chauffeur livreur"], offers.Select(o => Text(o, "title")));
        Assert.Equal(["very_close", "close", "far"], offers.Select(o => Text(o, "level")));
        Assert.Equal("Demande Excel", Text(offers[1], "reason"));
        Assert.Equal([false, true, false], offers.Select(o => o.GetProperty("isShort").GetBoolean()));
        Assert.Equal("2026-12-19", Text(offers[0], "postedOn"));
        Assert.StartsWith("https://", Text(offers[0], "url"), StringComparison.Ordinal);
        // R2 : 3 offres sur les 10 demandées, 2 crédits pris, 3 rendus.
        Assert.Equal((10, 2, 3), (Number(search, "requestedOffers"), Number(search, "price"), Number(search, "refundedCredits")));
        Assert.Equal(balance - 2, await Balance(access));

        using var listed = await Send(access, HttpMethod.Get, "/api/v1/me/job-searches");
        var summary = Assert.Single((await Body(listed)).EnumerateArray());
        Assert.Equal(("CM", false), (Text(summary, "countryCode"), summary.GetProperty("isRemote").GetBoolean()));
        Assert.Equal((id, 3, "ready"), (summary.GetProperty("id").GetGuid(), summary.GetProperty("offerCount").GetInt32(), Text(summary, "status")));
    }

    [Fact]
    public async Task UC112_the_search_goes_where_and_when_the_candidate_says()
    {
        var access = await SignUpWithGlobalCv();
        await Sql("UPDATE credit_balances SET available = 100");
        var id = Guid.CreateVersion7();
        using var first = await Search(access, Guid.CreateVersion7(), " comptable ", "");
        _time.Advance(TimeSpan.FromSeconds(1));
        using var second = await Ask(access, id, new
        {
            id,
            job = "Assistante",
            town = "",
            countryCode = "",
            offers = 20,
            isRemote = true,
            from = "2026-12-01",
            to = "2026-12-23",
            language = "fr",
        });
        Assert.Equal((HttpStatusCode.Accepted, 10), (second.StatusCode, Number(await Body(second), "credits")));
        await RunJobs();

        Assert.Equal(
            [
                new JobSearchQuery("comptable", "", "CM", "fr", null),
                new JobSearchQuery("Assistante", "", "", "fr", null) { Offers = 20, IsRemote = true, From = new DateOnly(2026, 12, 1), To = new DateOnly(2026, 12, 23) },
            ],
            _provider.Received);
        var search = await Read(access, id);
        Assert.Equal(("", "2026-12-01", "2026-12-23", 20), (Text(search, "countryCode"), Text(search, "from"), Text(search, "to"), Number(search, "requestedOffers")));
        Assert.True(search.GetProperty("isRemote").GetBoolean());
        // R5 : l'annonce qui n'est pas à distance est écartée.
        Assert.Equal(["Assistante", "Chauffeur livreur"], search.GetProperty("offers").EnumerateArray().Select(o => Text(o, "title")).Order());
        Assert.All(search.GetProperty("offers").EnumerateArray(), o => Assert.True(o.GetProperty("isRemote").GetBoolean()));
    }

    [Fact]
    public async Task UC112_R2_an_offer_already_found_is_not_paid_twice()
    {
        var access = await SignUpWithGlobalCv();
        await Sql("UPDATE credit_balances SET available = 100");
        using var first = await Search(access, Guid.CreateVersion7(), "Aide-comptable", "Douala");
        await RunJobs();
        var balance = await Balance(access);

        // Les mêmes annonces, cherchées sur une autre période.
        var id = Guid.CreateVersion7();
        using var second = await Ask(access, id, new
        {
            id,
            job = "Aide-comptable",
            town = "Douala",
            countryCode = "CM",
            offers = 10,
            from = "2026-12-01",
            to = "2026-12-25",
            language = "fr",
        });
        Assert.Equal(HttpStatusCode.Accepted, second.StatusCode);
        await RunJobs();

        Assert.Equal("NO_JOB_FOUND", Text(await Read(access, id), "errorCode"));
        Assert.Equal(balance, await Balance(access));
    }

    [Fact]
    public async Task UC096_R3_nothing_found_gives_the_credits_back()
    {
        var access = await SignUpWithGlobalCv();
        var balance = await Balance(access);
        var id = Guid.CreateVersion7();
        using var asked = await Search(access, id, "Couturier", "Kribi");

        Assert.Equal(1, await RunJobs());

        var search = await Read(access, id);
        Assert.Equal(("failed", "NO_JOB_FOUND"), (Text(search, "status"), Text(search, "errorCode")));
        Assert.Equal(balance, await Balance(access));
        // Rien trouvé ne se retente pas : une seule recherche payée au fournisseur.
        Assert.Single(_provider.Received);
    }

    [Fact]
    public async Task UC096_R13_empty_searches_do_not_empty_the_shared_budget()
    {
        var access = await SignUpWithGlobalCv();
        var id = Guid.CreateVersion7();
        using var first = await Search(access, id, "Couturier", "Kribi");
        await RunJobs();

        // R10 : la même recherche restée vide se rouvre, sans nouvel appel au fournisseur.
        using var again = await Search(access, Guid.CreateVersion7(), "couturier", "KRIBI");
        Assert.Equal((HttpStatusCode.OK, id), (again.StatusCode, (await Body(again)).GetProperty("searchId").GetGuid()));
        Assert.Equal(0, await RunJobs());

        foreach (var town in new[] { "Edea", "Buea" })
        {
            using var other = await Search(access, Guid.CreateVersion7(), "Couturier", town);
            Assert.Equal(1, await RunJobs());
        }

        await AssertRefused(HttpStatusCode.UnprocessableEntity, "JOB_SEARCH_EMPTY_LIMIT", await Search(access, Guid.CreateVersion7(), "Couturier", "Limbe"));
        Assert.Equal(3, _provider.Received.Count);
    }

    [Fact]
    public async Task UC096_R3_a_provider_that_fails_twice_gives_the_credits_back()
    {
        var access = await SignUpWithGlobalCv();
        var balance = await Balance(access);
        _provider.IsDown = true;
        var id = Guid.CreateVersion7();
        using var asked = await Search(access, id, "Comptable", "Douala");

        Assert.Equal(1, await RunJobs());

        Assert.Equal("JOB_SEARCH_UNAVAILABLE", Text(await Read(access, id), "errorCode"));
        Assert.Equal(balance, await Balance(access));
        Assert.Equal(2, _provider.Received.Count);
    }

    [Fact]
    public async Task UC096_R6_without_the_assistant_the_offers_come_by_date_without_a_level()
    {
        var access = await SignUpWithGlobalCv();
        ((InterruptibleCvAssistant)_factory.Services.GetRequiredService<ICvAssistant>()).Down.Add(nameof(ICvAssistant.RankOffers));
        var id = Guid.CreateVersion7();
        using var asked = await Search(access, id, "Aide-comptable", "Douala");
        await RunJobs();

        var offers = (await Read(access, id)).GetProperty("offers").EnumerateArray().ToList();
        Assert.Equal(["Chauffeur livreur", "Aide-comptable", "Agent administratif"], offers.Select(o => Text(o, "title")));
        Assert.All(offers, o => Assert.Equal(JsonValueKind.Null, o.GetProperty("level").ValueKind));
    }

    [Fact]
    public async Task UC096_R10_the_same_search_within_a_day_opens_again_for_free()
    {
        var access = await SignUpWithGlobalCv();
        var id = Guid.CreateVersion7();
        await Sql("UPDATE credit_balances SET available = 100");
        using var first = await Search(access, id, "Aide-comptable", "Douala");
        await RunJobs();
        var balance = await Balance(access);

        _time.Advance(TimeSpan.FromHours(8));
        access = await Renewed(access);
        using var again = await Search(access, Guid.CreateVersion7(), "aide comptable", "DOUALA");
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var reused = await Body(again);
        Assert.Equal((id, true, 0), (reused.GetProperty("searchId").GetGuid(), reused.GetProperty("isReused").GetBoolean(), reused.GetProperty("credits").GetInt32()));
        Assert.Equal(balance, await Balance(access));

        _time.Advance(TimeSpan.FromHours(17));
        access = await Renewed(access);
        using var nextDay = await Search(access, Guid.CreateVersion7(), "Aide-comptable", "Douala");
        Assert.Equal(HttpStatusCode.Accepted, nextDay.StatusCode);
    }

    [Fact]
    public async Task UC096_a_search_sent_twice_is_paid_once()
    {
        var access = await SignUpWithGlobalCv();
        var balance = await Balance(access);
        var id = Guid.CreateVersion7();

        using var first = await Search(access, id, "Aide-comptable", "Douala", "cle-1");
        using var second = await Search(access, id, "Aide-comptable", "Douala", "cle-1");

        Assert.Equal((HttpStatusCode.Accepted, HttpStatusCode.Accepted), (first.StatusCode, second.StatusCode));
        Assert.Equal(balance - 5, await Balance(access));
    }

    [Fact]
    public async Task UC096_R8_opening_an_offer_adds_it_once_to_my_offers_for_free()
    {
        var access = await SignUpWithGlobalCv();
        var id = Guid.CreateVersion7();
        using var asked = await Search(access, id, "Aide-comptable", "Douala");
        await RunJobs();
        var balance = await Balance(access);
        var found = (await Read(access, id)).GetProperty("offers")[0].GetProperty("id").GetGuid();

        using var opened = await Open(access, id, found);
        Assert.Equal(HttpStatusCode.Accepted, opened.StatusCode);
        Assert.Equal(found, (await Body(opened)).GetProperty("offerId").GetGuid());
        using var twice = await Open(access, id, found);
        Assert.Equal(HttpStatusCode.Accepted, twice.StatusCode);
        Assert.Equal(1, await RunJobs());

        using var read = await Send(access, HttpMethod.Get, $"/api/v1/me/job-offers/{found}");
        var offer = await Body(read);
        Assert.Equal(("ready", "search"), (Text(offer, "status"), Text(offer, "source")));
        Assert.Equal(("Aide-comptable", "Groupe Exemple"), (Text(offer.GetProperty("sheet"), "title"), Text(offer.GetProperty("sheet"), "company")));
        // On postule sur la page de l'annonce, que notre serveur n'a pas ouverte.
        Assert.Equal("https://emplois.exemple.test/aide-comptable-douala/metier", Text(offer.GetProperty("sheet").GetProperty("contact"), "url"));
        Assert.Equal(balance, await Balance(access));
        Assert.True((await Read(access, id)).GetProperty("offers")[0].GetProperty("isOpened").GetBoolean());
    }

    [Fact]
    public async Task UC096_the_refusals_take_no_credit()
    {
        var access = await SignUpWithGlobalCv();
        var balance = await Balance(access);

        await AssertRefused(HttpStatusCode.UnprocessableEntity, "JOB_SEARCH_INVALID", await Search(access, Guid.CreateVersion7(), "comptable 699000000", "Douala"));
        foreach (var refused in new object[]
        {
            new { id = Guid.CreateVersion7(), job = "Comptable", town = "", countryCode = "XX", offers = 10, language = "fr" },
            new { id = Guid.CreateVersion7(), job = "Comptable", town = "", countryCode = "", offers = 10, language = "fr" },
            new { id = Guid.CreateVersion7(), job = "Comptable", town = "", countryCode = "CM", offers = 200, language = "fr" },
            new { id = Guid.CreateVersion7(), job = "Comptable", town = "", countryCode = "CM", offers = 10, from = "2026-10-01", to = "2026-12-25", language = "fr" },
        })
        {
            await AssertRefused(HttpStatusCode.UnprocessableEntity, "JOB_SEARCH_INVALID", await Ask(access, Guid.CreateVersion7(), refused));
        }

        await AssertRefused(HttpStatusCode.NotFound, "TAILORED_CV_NOT_FOUND", await Search(access, Guid.CreateVersion7(), "Comptable", "", tailoredCvId: Guid.CreateVersion7()));
        await AssertRefused(HttpStatusCode.BadRequest, "IDEMPOTENCY_KEY_REQUIRED", await Search(access, Guid.CreateVersion7(), "Comptable", "", key: ""));
        _provider.MonthlySearches = 0;
        await AssertRefused(HttpStatusCode.ServiceUnavailable, "JOB_SEARCH_UNAVAILABLE", await Search(access, Guid.CreateVersion7(), "Comptable", "Douala"));

        Assert.Equal(balance, await Balance(access));
    }

    [Fact]
    public async Task UC096_R1_without_enough_credits_nothing_leaves()
    {
        var access = await SignUpWithGlobalCv();
        await Sql("UPDATE credit_balances SET available = 4, offered = 4");

        await AssertRefused(HttpStatusCode.UnprocessableEntity, "INSUFFICIENT_CREDITS", await Search(access, Guid.CreateVersion7(), "Comptable", "Douala"));

        Assert.Equal(0, await RunJobs());
        Assert.Empty(_provider.Received);
    }

    [Fact]
    public async Task UC096_R2_without_a_cv_the_search_says_so()
    {
        var access = await SignUp();
        await Relay();

        await AssertRefused(HttpStatusCode.NotFound, "GLOBAL_CV_NOT_FOUND", await Search(access, Guid.CreateVersion7(), "Comptable", "Douala"));
        using var options = await Send(access, HttpMethod.Get, "/api/v1/me/job-searches/options");
        Assert.False((await Body(options)).GetProperty("hasCv").GetBoolean());
    }

    [Fact]
    public async Task UC096_R13_ten_searches_a_day_and_a_monthly_budget()
    {
        var access = await SignUpWithGlobalCv();
        await Sql("UPDATE credit_balances SET available = 100");
        string[] jobs = ["comptable", "chauffeur", "cuisinier", "soudeur", "maçon", "vendeur", "caissier", "infirmier", "gardien", "coiffeur"];
        foreach (var job in jobs)
        {
            using var asked = await Search(access, Guid.CreateVersion7(), job, "Douala");
            Assert.Equal(HttpStatusCode.Accepted, asked.StatusCode);
        }

        await AssertRefused(HttpStatusCode.UnprocessableEntity, "JOB_SEARCH_DAILY_LIMIT", await Search(access, Guid.CreateVersion7(), "menuisier", "Douala"));
        _provider.MonthlySearches = 10;
        using var options = await Send(access, HttpMethod.Get, "/api/v1/me/job-searches/options");
        Assert.False((await Body(options)).GetProperty("isOpen").GetBoolean());
        await AssertRefused(HttpStatusCode.ServiceUnavailable, "JOB_SEARCH_UNAVAILABLE", await Search(access, Guid.CreateVersion7(), "menuisier", "Douala"));
    }

    [Fact]
    public async Task UC112_R13_a_search_of_20_offers_counts_for_two()
    {
        var access = await SignUpWithGlobalCv();
        await Sql("UPDATE credit_balances SET available = 100");
        using var asked = await Ask(access, Guid.CreateVersion7(), new { id = Guid.CreateVersion7(), job = "Soudeur", town = "", countryCode = "CM", offers = 20, language = "fr" });
        Assert.Equal(HttpStatusCode.Accepted, asked.StatusCode);

        _provider.MonthlySearches = 2;
        await AssertRefused(HttpStatusCode.ServiceUnavailable, "JOB_SEARCH_UNAVAILABLE", await Search(access, Guid.CreateVersion7(), "Vendeur", "Douala"));

        // Avant elle : 13 recherches de 20 offres et une d'avant UC-112, sans nombre, qui en vaut 10. Il reste 10 offres sur 300.
        _provider.MonthlySearches = 1_000;
        await Sql("""
            UPDATE job_searches SET requested_at = requested_at - interval '2 days';
            WITH jobs AS (
                INSERT INTO ai_jobs (id, user_id, kind, idempotency_key, requested_at)
                SELECT gen_random_uuid(), j.user_id, j.kind, 'avant-' || n, s.requested_at
                FROM job_searches s JOIN ai_jobs j ON j.id = s.job_id, generate_series(1, 14) n
                RETURNING id, user_id, requested_at, idempotency_key
            )
            INSERT INTO job_searches (id, user_id, job_id, query, query_hash, requested_at)
            SELECT gen_random_uuid(), jobs.user_id, jobs.id,
                   CASE WHEN jobs.idempotency_key = 'avant-1' THEN s.query - 'offers' ELSE s.query END, repeat('a', 64), jobs.requested_at
            FROM jobs, job_searches s
            """);
        using var last = await Search(access, Guid.CreateVersion7(), "Vendeur", "Douala");
        Assert.Equal(HttpStatusCode.Accepted, last.StatusCode);
        await AssertRefused(HttpStatusCode.UnprocessableEntity, "JOB_SEARCH_MONTHLY_LIMIT", await Search(access, Guid.CreateVersion7(), "Caissier", "Douala"));
    }

    [Fact]
    public async Task UC096_R4_the_options_come_from_the_cv_then_the_country()
    {
        var access = await SignUpWithGlobalCv();
        using var read = await Send(access, HttpMethod.Get, "/api/v1/me/job-searches/options?language=fr");
        var options = await Body(read);

        Assert.Equal((true, true, "CM"), (options.GetProperty("isOpen").GetBoolean(), options.GetProperty("hasCv").GetBoolean(), Text(options, "countryCode")));
        Assert.Equal([(10, 5), (20, 10)], options.GetProperty("prices").EnumerateArray().Select(p => (Number(p, "offers"), Number(p, "credits"))));
        Assert.Equal(["Assistante", "Aide-comptable"], options.GetProperty("jobs").EnumerateArray().Select(j => j.GetString()));
        var towns = options.GetProperty("towns").EnumerateArray().Select(t => t.GetString()).ToList();
        Assert.Equal("Douala", towns[0]);
        Assert.Contains("Yaoundé", towns);
        Assert.Single(towns, "Douala");
    }

    [Fact]
    public async Task UC096_a_search_belongs_to_its_owner()
    {
        var access = await SignUpWithGlobalCv();
        var id = Guid.CreateVersion7();
        using var asked = await Search(access, id, "Aide-comptable", "Douala");
        await RunJobs();
        var found = (await Read(access, id)).GetProperty("offers")[0].GetProperty("id").GetGuid();
        var stranger = await SignUpWithGlobalCv("699999999");

        await AssertRefused(HttpStatusCode.NotFound, "JOB_SEARCH_NOT_FOUND", await Send(stranger, HttpMethod.Get, $"/api/v1/me/job-searches/{id}"));
        await AssertRefused(HttpStatusCode.NotFound, "JOB_SEARCH_NOT_FOUND", await Open(stranger, id, found));
        using var listed = await Send(stranger, HttpMethod.Get, "/api/v1/me/job-searches");
        Assert.Empty((await Body(listed)).EnumerateArray());
        // La même recherche d'un autre compte ne se rouvre pas chez lui : il la paie.
        using var own = await Search(stranger, Guid.CreateVersion7(), "Aide-comptable", "Douala");
        Assert.Equal(HttpStatusCode.Accepted, own.StatusCode);
    }

    [Fact]
    public async Task UC112_R10_a_search_and_its_offers_are_erased_after_60_days()
    {
        var access = await SignUpWithGlobalCv();
        using var asked = await Search(access, Guid.CreateVersion7(), "Aide-comptable", "Douala");
        await RunJobs();

        Assert.Equal((1, 3), await KeptAfter(TimeSpan.FromDays(59)));
        Assert.Equal((0, 0), await KeptAfter(TimeSpan.FromDays(2)));

        async Task<(int Searches, int Offers)> KeptAfter(TimeSpan delay)
        {
            _time.Advance(delay);
            await _factory.Services.GetRequiredService<ExpiredContactsPurger>().RunOnce(TestContext.Current.CancellationToken);
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
            return (await db.JobSearches.CountAsync(TestContext.Current.CancellationToken), await db.JobSearchResults.CountAsync(TestContext.Current.CancellationToken));
        }
    }

    [Fact]
    public async Task UC037_deleting_the_cv_erases_what_the_searches_said_of_it()
    {
        var access = await SignUpWithGlobalCv();
        var id = Guid.CreateVersion7();
        using var asked = await Search(access, id, "Aide-comptable", "Douala");
        await RunJobs();
        using var deleted = await Send(access, HttpMethod.Delete, "/api/v1/me/cv");
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        await Relay();

        var offers = (await Read(access, id)).GetProperty("offers").EnumerateArray().ToList();
        Assert.Equal(3, offers.Count);
        Assert.All(offers, o => Assert.Equal("", Text(o, "reason")));
    }

    [Fact]
    public async Task One_account_with_many_jobs_delays_only_itself()
    {
        var busy = await SignUpWithGlobalCv();
        await Sql("UPDATE credit_balances SET available = 100");
        foreach (var job in new[] { "comptable", "chauffeur", "cuisinier", "soudeur", "maçon", "vendeur", "caissier", "infirmier", "gardien", "coiffeur" })
        {
            using var asked = await Search(busy, Guid.CreateVersion7(), job, "Douala");
        }

        var other = await SignUpWithGlobalCv("699999999");
        var id = Guid.CreateVersion7();
        using var late = await Search(other, id, "Aide-comptable", "Douala");

        Assert.Equal(3, await RunJobs());
        Assert.Equal("ready", (await Read(other, id)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task A_search_waits_in_its_own_lane_and_delays_no_other_job()
    {
        var access = await SignUpWithGlobalCv();
        using var asked = await Search(access, Guid.CreateVersion7(), "Aide-comptable", "Douala");
        using var score = await Send(access, HttpMethod.Post, "/api/v1/me/cv/score");
        var runner = _factory.Services.GetRequiredService<AiJobRunner>();

        Assert.Equal(1, await runner.RunOnce(TestContext.Current.CancellationToken, slow: false));
        Assert.Empty(_provider.Received);
        Assert.Equal(1, await runner.RunOnce(TestContext.Current.CancellationToken, slow: true));
        Assert.Single(_provider.Received);
    }

    /// <summary>La recherche scriptée, qu'on peut mettre en panne ou fermer, et qui note ce qu'elle reçoit.</summary>
    private sealed class SwitchableProvider(ScriptedJobSearchProvider inner) : IJobSearchProvider
    {
        public bool IsDown { get; set; }

        public int MonthlySearches { get; set; } = 1_000;

        public List<JobSearchQuery> Received { get; } = [];

        public Task<IReadOnlyList<FoundPosting>> Find(JobSearchQuery query, CancellationToken cancellationToken)
        {
            Received.Add(query);
            return IsDown ? throw new JobSearchUnavailable() : inner.Find(query, cancellationToken);
        }
    }

    private Task<HttpResponseMessage> Search(string access, Guid id, string job, string town, string? key = null, Guid? tailoredCvId = null) =>
        Ask(access, id, new { id, job, town, countryCode = "CM", offers = 10, language = "fr", tailoredCvId }, key);

    private Task<HttpResponseMessage> Ask(string access, Guid id, object body, string? key = null) => Send(
        access, HttpMethod.Post, "/api/v1/me/job-searches", JsonSerializer.Serialize(body), key is "" ? null : key ?? $"cle-{id}");

    private Task<HttpResponseMessage> Open(string access, Guid searchId, Guid resultId) =>
        Send(access, HttpMethod.Post, $"/api/v1/me/job-searches/{searchId}/results/{resultId}/offer");

    private async Task<JsonElement> Read(string access, Guid id)
    {
        using var response = await Send(access, HttpMethod.Get, $"/api/v1/me/job-searches/{id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await Body(response);
    }

    private static string? Text(JsonElement element, string name) => element.GetProperty(name).GetString();

    private static int Number(JsonElement element, string name) => element.GetProperty(name).GetInt32();

    /// <summary>L'horloge a avancé : le jeton de 5 minutes est fini, on en signe un pour le même compte.</summary>
    private async Task<string> Renewed(string access)
    {
        using var scope = _factory.Services.CreateScope();
        var userId = await scope.ServiceProvider.GetRequiredService<CvIaDbContext>().Users.Select(u => u.Id).SingleAsync(TestContext.Current.CancellationToken);
        Assert.NotEmpty(access);
        return CvIaApiFactory.CreateToken(userId, now: _time.GetUtcNow());
    }

    private async Task Sql(string sql)
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<CvIaDbContext>().Database.ExecuteSqlRawAsync(sql, TestContext.Current.CancellationToken);
    }

    private async Task<string> SignUpWithGlobalCv(string nationalNumber = "612345678")
    {
        var access = await SignUp(nationalNumber);
        await Relay();
        using var me = await Send(access, HttpMethod.Get, "/api/v1/me");
        var userId = (await Body(me)).GetProperty("id").GetGuid();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        db.UserEmails.Add(new UserEmailRecord { UserId = userId, Email = $"{nationalNumber}@mail.cm", VerifiedAt = Start });
        db.GlobalCvs.Add(new GlobalCvRecord
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Content = CvDocumentJson.Serialize(GlobalCv),
            SchemaVersion = CvDocument.SchemaVersion,
            UpdatedAt = Start,
        });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return access;
    }

    private async Task<string> SignUp(string nationalNumber = "612345678")
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Request(null, HttpMethod.Post, "/api/v1/auth/otp/request",
            $$"""{"countryCode":"CM","nationalNumber":"{{nationalNumber}}","channel":"whatsapp","uiLanguage":"fr","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""");
        using var requested = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
        var device = requested.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_device=", StringComparison.Ordinal)).Split(';')[0];

        using var verify = Request(null, HttpMethod.Post, "/api/v1/auth/otp/verify", $$"""{"phoneNumber":"+237{{nationalNumber}}","code":"{{_otp.Sent[^1].Code}}"}""");
        verify.Headers.Add("Cookie", device);
        using var verified = await client.SendAsync(verify, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        var access = verified.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_at=", StringComparison.Ordinal)).Split(';')[0];
        return access["cvia_at=".Length..];
    }

    private static async Task AssertRefused(HttpStatusCode status, string code, HttpResponseMessage response)
    {
        using (response)
        {
            Assert.Equal((status, code), (response.StatusCode, (await Body(response)).GetProperty("code").GetString()));
        }
    }

    private async Task Relay() =>
        await _factory.Services.GetRequiredService<OutboxProcessor>().ProcessBatch(TestContext.Current.CancellationToken);

    private Task<int> RunJobs() => _factory.Services.GetRequiredService<AiJobRunner>().RunOnce(TestContext.Current.CancellationToken);

    private async Task<int> Balance(string access)
    {
        using var credits = await Send(access, HttpMethod.Get, "/api/v1/me/credits");
        return (await Body(credits)).GetProperty("balance").GetInt32();
    }

    private async Task<HttpResponseMessage> Send(string access, HttpMethod method, string url, string? json = null, string? key = null)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Request(access, method, url, json);
        if (key is not null)
        {
            request.Headers.Add("Idempotency-Key", key);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static HttpRequestMessage Request(string? access, HttpMethod method, string url, string? json = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        request.Headers.Add("X-CvIa-Request", "1");
        if (access is not null)
        {
            request.Headers.Add("Cookie", $"cvia_at={access}");
        }

        return request;
    }

    private static async Task<JsonElement> Body(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.Clone();
    }
}