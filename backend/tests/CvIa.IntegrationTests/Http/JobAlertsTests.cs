using System.Collections.Concurrent;
using System.Data.Common;
using System.Net;
using System.Text.Json;

using CvIa.Application.Cv.Ports;
using CvIa.Application.JobAlerts;
using CvIa.Application.JobOffers;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Notifications.Ports;
using CvIa.Domain.Cv;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.JobApplications;
using CvIa.Infrastructure.JobApplications.Persistence;
using CvIa.Infrastructure.JobOffers.Persistence;
using CvIa.Infrastructure.Notifications.Daily;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// UC-103 et UC-104 en E2E : créer une alerte, recevoir ses offres de notre base une fois par jour (UC-121 A1 à A3), être rappelé avant une date limite. Assistant
/// scripté, aucun appel au fournisseur ; les notifications et les e-mails sont gardés par des fakes. Le test lance lui-même le tour du jour.
/// </summary>
public sealed class JobAlertsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Alerts = "/api/v1/me/job-alerts";
    private const string Settings = "/api/v1/me/notifications";
    private const string Browser = "https://fcm.googleapis.com/fcm/send/telephone-awa";

    private static readonly DateTimeOffset Start = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    private readonly RecordingPush _push = new();
    private readonly RecordingMailer _mailer = new();
    private readonly CountingProvider _provider = new();
    private static readonly DateOnly Today = new(2026, 12, 25);

    private CandidateApi _api = null!;

    public async ValueTask InitializeAsync()
    {
        _api = await CandidateApi.Start(postgres, Start, Configure);
        await _api.Sql("""
            UPDATE prepared_countries SET ready_since = now() WHERE country_code = 'CM';
            INSERT INTO trades (code, name_fr, name_en) VALUES ('2411', 'Comptable', 'Accountant'), ('5230', 'Caissier', 'Cashier');
            INSERT INTO trade_names (name_key, trade_code, origin, created_at)
            VALUES ('comptable', '2411', 'seed', now()), ('caissier', '5230', 'seed', now());
            """);
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC121_A3_three_offers_are_given_and_the_others_are_announced_with_their_price()
    {
        var access = await Candidate();
        await _api.VerifyEmail(access, "awa@exemple.test");
        await Save(access, Alert());
        await Postings(3, "Comptable");
        await Postings(2, "Aide-comptable");
        await Postings(4, "Comptable", "Saisie sur Sage.");

        Assert.Equal(1, await Round());

        var mine = await _api.Read(access, Alerts);
        Assert.Equal(3, mine.GetProperty("maxFreeOffers").GetInt32());
        // Les plus proches d'abord ; une annonce trop loin du CV n'est pas donnée.
        Assert.Equal(
            ["Aide-comptable:very_close", "Aide-comptable:very_close", "Comptable:close"],
            Offers(mine).Select(o => $"{o.GetProperty("title").GetString()}:{o.GetProperty("level").GetString()}").Order());
        var alert = mine.GetProperty("alerts")[0];
        Assert.False(alert.GetProperty("isWaiting").GetBoolean());
        Assert.Equal((6, 3), Others(alert));
        var mail = Assert.Single(_mailer.Sent);
        Assert.Equal((3, 6, 3), (mail.Offers.Count, mail.Others.Offers, mail.Others.Credits));
        Assert.Single(Rankings);
        Assert.Equal(0, _provider.Count);
        Assert.Equal(3, await Obtained());

        // Le lendemain sans annonce neuve : ni tri ni message, et les 6 autres ne redeviennent pas gratuites.
        _api.Time.Advance(TimeSpan.FromDays(1));
        Assert.Equal(0, await Round());
        access = await _api.SignUp();
        Assert.Equal((1, 1, 3), (Rankings.Count, _mailer.Sent.Count, await Obtained()));
        Assert.Equal((0, 0), Others((await _api.Read(access, Alerts)).GetProperty("alerts")[0]));
        var count = await _api.Expect(
            HttpStatusCode.OK, access, HttpMethod.Post, "/api/v1/me/job-searches/count",
            new { job = "Comptable", town = "Douala", countryCode = "CM", isRemote = false });
        Assert.Equal(6, count.GetProperty("offers").GetInt32());
    }

    [Fact]
    public async Task UC121_A2_the_three_alerts_pass_together_in_one_ranking_of_twenty_postings_at_most()
    {
        var access = await Candidate();
        var first = await Save(access, Alert());
        var second = await Save(access, Alert(job: "Caissier"));
        await Save(access, Alert(job: "Aide-comptable"));
        await Postings(25, "Aide-comptable");
        await Postings(2, "Aide-comptable caissier", trade: "5230");

        await Round();

        var call = Assert.Single(Rankings);
        var ranked = (IReadOnlyList<OfferBrief>)call.Arguments[1]!;
        Assert.Equal(20, ranked.Count);
        Assert.Equal(2, ranked.Count(offer => offer.Title == "Aide-comptable caissier"));
        var mine = await _api.Read(access, Alerts);
        Assert.Equal(3, Offers(mine).Count);
        // Une annonce n'est comptée que pour une alerte : le message additionne sans doublon.
        Assert.Equal(27 - 3, mine.GetProperty("alerts").EnumerateArray().Sum(a => Others(a).Offers));
        Assert.Equal([first, second], mine.GetProperty("alerts").EnumerateArray().Take(2).Select(a => a.GetProperty("id").GetGuid()));
    }

    [Fact]
    public async Task UC121_A3_a_round_cut_after_the_gift_gives_nothing_more()
    {
        var access = await Candidate();
        await _api.VerifyEmail(access, "awa@exemple.test");
        await Save(access, Alert());
        await Postings(9, "Aide-comptable");
        // La coupure : les offres sont données, le message du jour n'est pas écrit.
        await Find(await _api.UserId(access));

        Assert.Equal(1, await Round());

        Assert.Equal(3, Offers(await _api.Read(access, Alerts)).Count);
        Assert.Equal((3L, 1), (await Obtained(), Rankings.Count));
        Assert.Equal(3, Assert.Single(_mailer.Sent).Offers.Count);
    }

    [Fact]
    public async Task UC121_A3_two_rounds_at_once_give_three_offers_in_all()
    {
        var access = await Candidate();
        await Save(access, Alert());
        await Postings(9, "Aide-comptable");
        var userId = await _api.UserId(access);

        await Task.WhenAll(Find(userId), Find(userId));

        Assert.Equal(3, Offers(await _api.Read(access, Alerts)).Count);
        Assert.Equal(3, await Obtained());
    }

    [Fact]
    public async Task UC121_A1_without_the_posts_of_last_night_nothing_is_ranked_nor_sent()
    {
        var access = await Candidate();
        await _api.VerifyEmail(access, "awa@exemple.test");
        await Save(access, Alert());
        await Postings(3, "Aide-comptable", addedOn: Today.AddDays(-1));

        Assert.Equal(0, await Round());

        Assert.Equal((0, 0, 0), (_mailer.Sent.Count, Rankings.Count, _provider.Count));
        var alert = (await _api.Read(access, Alerts)).GetProperty("alerts")[0];
        Assert.Equal((0, 0), Others(alert));
    }

    [Fact]
    public async Task UC121_A1_in_a_country_not_ready_the_alert_waits()
    {
        var access = await Candidate();
        await Save(access, Alert());
        await Postings(3, "Aide-comptable");
        await _api.Sql("UPDATE prepared_countries SET ready_since = NULL");

        await Round();

        var alert = (await _api.Read(access, Alerts)).GetProperty("alerts")[0];
        Assert.True(alert.GetProperty("isWaiting").GetBoolean());
        Assert.Equal((0, 0), Others(alert));
        Assert.Equal((0, 0), (Rankings.Count, _provider.Count));
        await _api.Refused(
            HttpStatusCode.UnprocessableEntity, "JOB_SEARCH_NOTHING_NEW", access, HttpMethod.Post,
            $"{Alerts}/{alert.GetProperty("id").GetGuid()}/searches", new { id = Guid.CreateVersion7(), offers = 1 }, "attente");
    }

    [Fact]
    public async Task UC121_A3_the_others_are_bought_like_a_search_and_only_by_their_owner()
    {
        var access = await Candidate(credits: 20);
        var other = await Candidate(number: "677777777", credits: 20);
        var alertId = await Save(access, Alert());
        await Postings(8, "Aide-comptable");
        var url = $"{Alerts}/{alertId}/searches";
        var id = Guid.CreateVersion7();

        // Avant le tour du jour, rien n'est à vendre : 3 de ces annonces sont gratuites.
        Assert.Equal((0, 0), Others((await _api.Read(access, Alerts)).GetProperty("alerts")[0]));
        await _api.Refused(
            HttpStatusCode.UnprocessableEntity, "JOB_SEARCH_NOTHING_NEW", access, HttpMethod.Post, url, new { id, offers = 5 }, "tot");
        await Round();
        Assert.Equal((5, 3), Others((await _api.Read(access, Alerts)).GetProperty("alerts")[0]));

        await _api.Refused(HttpStatusCode.NotFound, "JOB_ALERT_NOT_FOUND", other, HttpMethod.Post, url, new { id, offers = 5 }, "autre");
        await _api.Expect(HttpStatusCode.BadRequest, access, HttpMethod.Post, url, new { id, offers = 21 }, "trop");
        await _api.Expect(HttpStatusCode.Unauthorized, null, HttpMethod.Post, url, new { id, offers = 5 }, "sans");
        var bought = await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, url, new { id, offers = 5 }, "achat");
        var again = await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Post, url, new { id, offers = 5 }, "achat");

        Assert.Equal((5, 3, "ready", "running"), (
            bought.GetProperty("offers").GetArrayLength(), bought.GetProperty("price").GetInt32(), bought.GetProperty("status").GetString(),
            bought.GetProperty("ranking").GetString()));
        Assert.Equal(id, again.GetProperty("id").GetGuid());
        Assert.Equal((17, 20), (await _api.Balance(access), await _api.Balance(other)));
        Assert.Equal(0, _provider.Count);
        Assert.Equal((0, 0), Others((await _api.Read(access, Alerts)).GetProperty("alerts")[0]));
        Assert.Equal(8, await Obtained());
        await _api.Refused(
            HttpStatusCode.UnprocessableEntity, "JOB_SEARCH_NOTHING_NEW", access, HttpMethod.Post, url,
            new { id = Guid.CreateVersion7(), offers = 1 }, "rien");
    }

    [Fact]
    public async Task UC121_A3_two_purchases_at_once_with_credits_for_one_are_debited_once()
    {
        var access = await Candidate(credits: 3);
        var alertId = await Save(access, Alert());
        await Postings(13, "Aide-comptable");
        await Round();
        var url = $"{Alerts}/{alertId}/searches";

        var answers = await Task.WhenAll(
            _api.Send(access, HttpMethod.Post, url, new { id = Guid.CreateVersion7(), offers = 5 }, "un"),
            _api.Send(access, HttpMethod.Post, url, new { id = Guid.CreateVersion7(), offers = 5 }, "deux"));

        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.UnprocessableEntity], answers.Select(a => a.StatusCode).Order());
        Assert.Equal((0, 8L), (await _api.Balance(access), await Obtained()));
    }

    [Fact]
    public async Task UC121_A1_only_the_wanted_contract_counts_and_is_sold()
    {
        var access = await Candidate(credits: 20);
        var alertId = await Save(access, Alert(contractType: "cdi"));
        await Postings(5, "Comptable");
        await Postings(4, "Comptable", "Stage de 6 mois.", contract: "internship");

        await Round();

        Assert.Equal((5, 3), Others((await _api.Read(access, Alerts)).GetProperty("alerts")[0]));
        var bought = await _api.Expect(
            HttpStatusCode.Created, access, HttpMethod.Post, $"{Alerts}/{alertId}/searches", new { id = Guid.CreateVersion7(), offers = 20 }, "achat");
        Assert.Equal(5, bought.GetProperty("offers").GetArrayLength());
    }

    [Fact]
    public async Task UC121_A1_the_night_is_read_through_its_index()
    {
        await Postings(3, "Aide-comptable");
        using var scope = _api.Factory.Services.CreateScope();
        var asked = OpenPostingsCriteria.Of(
            new JobSearchQuery("Comptable", "Douala", "CM", "fr", null), ["CM"], new Dictionary<string, KnownTradeName>(), Today)
            with
        { AddedOn = Today };
        _commands.Seen.Clear();
        await scope.ServiceProvider.GetRequiredService<IOpenPostings>()
            .List(Guid.CreateVersion7(), asked, 200, TestContext.Current.CancellationToken);
        var (sql, parameters) = Assert.Single(_commands.Seen, c => c.Sql.Contains("chosen AS", StringComparison.Ordinal));
        await using var connection = new NpgsqlConnection(await _api.Db(db => Task.FromResult(db.Database.GetConnectionString()!)));
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using (var off = new NpgsqlCommand("SET enable_seqscan = off", connection))
        {
            await off.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        await using var command = new NpgsqlCommand("EXPLAIN " + sql, connection);
        command.Parameters.AddRange(parameters);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var plan = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            plan.Add(reader.GetString(0));
        }

        TestContext.Current.TestOutputHelper?.WriteLine(string.Join('\n', plan));
        Assert.Contains(plan, line => line.Contains("ix_job_posting_contents_added_on", StringComparison.Ordinal));
    }

    [Fact]
    public async Task UC103_R4_the_wanted_closeness_shows_or_hides_the_offers_received()
    {
        var access = await Candidate();
        var id = await Save(access, Alert());
        await Postings(1, "Aide-comptable");
        await Postings(1, "Comptable", "Saisie sur Sage.");
        await Round();
        Assert.Equal(2, Offers(await _api.Read(access, Alerts)).Count);

        await Save(access, Alert(minLevel: "very_close"), id);

        Assert.Single(Offers(await _api.Read(access, Alerts)));
    }

    [Fact]
    public async Task UC103_the_assistant_down_means_nothing_new_today_and_never_a_made_up_closeness()
    {
        var access = await Candidate();
        await _api.VerifyEmail(access, "awa@exemple.test");
        await Save(access, Alert());
        await Postings(3, "Aide-comptable");
        _api.BreakAssistant(nameof(ICvAssistant.RankOffers));

        Assert.Equal(0, await Round());

        Assert.Empty(Offers(await _api.Read(access, Alerts)));
        Assert.Empty(_mailer.Sent);
        Assert.Equal(0, await Obtained());
    }

    [Fact]
    public async Task UC121_R7_an_offer_received_opens_without_ai_and_only_a_short_one_shows_its_address()
    {
        var access = await Candidate();
        var other = await Candidate(number: "677777777");
        await Save(access, Alert());
        await Postings(1, "Aide-comptable", new string('a', 400), url: "https://sawa.test/long");
        await Postings(1, "Aide-comptable principal", "Appelez-nous.", url: "https://sawa.test/court");
        await Round();
        var offers = Offers(await _api.Read(access, Alerts)).ToDictionary(o => o.GetProperty("title").GetString()!);
        Assert.Equal(("", ""), (offers["Aide-comptable"].GetProperty("url").GetString(), offers["Aide-comptable"].GetProperty("source").GetString()));
        Assert.Equal("https://sawa.test/court", offers["Aide-comptable principal"].GetProperty("url").GetString());
        var id = offers["Aide-comptable"].GetProperty("id").GetGuid();
        var balance = await _api.Balance(access);

        await _api.Refused(HttpStatusCode.NotFound, "JOB_ALERT_NOT_FOUND", other, HttpMethod.Post, $"{Alerts}/offers/{id}/offer");
        var opened = await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Alerts}/offers/{id}/offer");
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Alerts}/offers/{id}/offer");

        Assert.Equal((id, JsonValueKind.Null), (opened.GetProperty("offerId").GetGuid(), opened.GetProperty("jobId").ValueKind));
        Assert.Equal("ready", (await _api.Read(access, $"/api/v1/me/job-offers/{id}")).GetProperty("status").GetString());
        Assert.Equal(balance, await _api.Balance(access));
        Assert.DoesNotContain("sawa.test/long", (await _api.Read(access, "/api/v1/me/offers")).GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC103_an_alert_belongs_to_its_account_and_stopping_it_removes_its_offers()
    {
        var access = await Candidate();
        var other = await Candidate(number: "677777777");
        var id = await Save(access, Alert());
        await Postings(1, "Aide-comptable");
        await Round();

        await _api.Expect(HttpStatusCode.Conflict, other, HttpMethod.Put, $"{Alerts}/{id}", Alert());
        await _api.Refused(HttpStatusCode.NotFound, "JOB_ALERT_NOT_FOUND", other, HttpMethod.Delete, $"{Alerts}/{id}");
        Assert.Equal(1, (await _api.Read(access, Alerts)).GetProperty("alerts").GetArrayLength());

        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, $"{Alerts}/{id}");
        var mine = await _api.Read(access, Alerts);
        Assert.Equal((0, 0), (mine.GetProperty("alerts").GetArrayLength(), mine.GetProperty("offers").GetArrayLength()));
    }

    [Fact]
    public async Task UC103_an_alert_needs_a_global_cv_and_there_are_three_at_most()
    {
        var empty = await _api.SignUp("677777777");
        await _api.Refused(HttpStatusCode.NotFound, "GLOBAL_CV_NOT_FOUND", empty, HttpMethod.Put, $"{Alerts}/{Guid.CreateVersion7()}", Alert());

        var access = await _api.SignUpWithGlobalCv();
        foreach (var job in new[] { "Comptable", "Caissier", "Magasinier" })
        {
            await Save(access, Alert(job: job));
        }

        await _api.Refused(HttpStatusCode.UnprocessableEntity, "JOB_ALERT_LIMIT", access, HttpMethod.Put, $"{Alerts}/{Guid.CreateVersion7()}", Alert());
        await _api.Expect(HttpStatusCode.BadRequest, access, HttpMethod.Put, $"{Alerts}/{Guid.CreateVersion7()}", Alert(contractType: "other"));
        await _api.Expect(HttpStatusCode.Unauthorized, null, HttpMethod.Get, Alerts);
    }

    [Fact]
    public async Task Nobody_is_told_at_night_nor_after_leaving()
    {
        await Postings(1, "Aide-comptable");
        var gone = await Candidate();
        await Save(gone, Alert());
        var userId = await _api.UserId(gone);
        await _api.Sql($"INSERT INTO user_deletions (user_id, requested_at, confirmed_by) VALUES ('{userId}', now(), 'sms')");
        await Round();
        Assert.Empty(Rankings);

        var asleep = await Candidate(number: "677777777");
        await Save(asleep, Alert());
        _api.Time.Advance(TimeSpan.FromHours(12));
        await Round();
        Assert.Empty(Rankings);

        _api.Time.Advance(TimeSpan.FromDays(31) - TimeSpan.FromHours(12));
        await Round();
        Assert.Empty(Rankings);
    }

    [Fact]
    public async Task UC103_offers_and_notices_leave_after_30_days()
    {
        var access = await Candidate();
        await Save(access, Alert());
        await Postings(1, "Aide-comptable");
        await Round();
        _api.Time.Advance(TimeSpan.FromDays(31));

        await _api.Factory.Services.GetRequiredService<ExpiredContactsPurger>().RunOnce(TestContext.Current.CancellationToken);

        Assert.Equal((0, 0, 1), await _api.Db(async db => (
            await db.JobAlertOffers.CountAsync(TestContext.Current.CancellationToken),
            await db.DailyNotices.CountAsync(TestContext.Current.CancellationToken),
            await db.JobAlerts.CountAsync(TestContext.Current.CancellationToken))));
    }

    [Fact]
    public async Task UC104_a_deadline_is_recalled_two_days_before_unless_sent_or_turned_off()
    {
        var access = await _api.SignUpWithGlobalCv();
        await _api.VerifyEmail(access, "awa@exemple.test");
        var today = DateOnly.FromDateTime(Start.UtcDateTime);
        var due = await Offer(access, "Caissier", today.AddDays(2));
        var next = await Offer(access, "Magasinier", today.AddDays(3));
        await Offer(access, "Vendeur", today.AddDays(-1));

        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Put, Settings, new { remindsDeadlines = false });
        await Round();
        Assert.Empty(_mailer.Sent);
        var settings = await _api.Read(access, Settings);
        Assert.False(settings.GetProperty("remindsDeadlines").GetBoolean());
        Assert.Equal(due, Assert.Single(settings.GetProperty("deadlines").EnumerateArray()).GetProperty("offerId").GetGuid());

        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Put, Settings, new { remindsDeadlines = true });
        Assert.Equal(1, await Round());
        Assert.Equal(("Caissier", today.AddDays(2)), Assert.Single(_mailer.Sent).Deadlines.Select(d => (d.Title, d.Deadline)).Single());

        // Le lendemain, c'est l'offre suivante ; elle est déjà envoyée.
        await Applied(access, next);
        _api.Time.Advance(TimeSpan.FromDays(1));
        Assert.Equal(0, await Round());
    }

    [Fact]
    public async Task A_phone_that_accepts_notifications_replaces_the_email_until_it_leaves()
    {
        var access = await _api.SignUpWithGlobalCv();
        await _api.VerifyEmail(access, "awa@exemple.test");
        await Offer(access, "Caissier", DateOnly.FromDateTime(Start.UtcDateTime).AddDays(2));
        await Offer(access, "Magasinier", DateOnly.FromDateTime(Start.UtcDateTime).AddDays(3));
        var before = await _api.Read(access, Settings);
        Assert.Equal(("cle-publique", false, true), (before.GetProperty("pushPublicKey").GetString(), before.GetProperty("hasPush").GetBoolean(), before.GetProperty("emailVerified").GetBoolean()));
        await Subscribe(access, Browser);
        Assert.True((await _api.Read(access, Settings)).GetProperty("hasPush").GetBoolean());

        Assert.Equal(1, await Round());
        Assert.Equal(Browser, Assert.Single(_push.Sent));
        Assert.Empty(_mailer.Sent);

        _push.Delivery = PushDelivery.Gone;
        _api.Time.Advance(TimeSpan.FromDays(1));
        Assert.Equal(1, await Round());
        Assert.Single(_mailer.Sent);
        Assert.Equal(0, await _api.Db(db => db.PushSubscriptions.CountAsync(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task A_browser_warns_the_last_account_only_and_an_account_has_five_devices()
    {
        var first = await _api.SignUp();
        var second = await _api.SignUp("677777777");
        await _api.Refused(
            HttpStatusCode.UnprocessableEntity, "PUSH_SUBSCRIPTION_INVALID", first, HttpMethod.Put, $"/api/v1/me/push-subscriptions/{Guid.CreateVersion7()}",
            new { endpoint = "https://interne.exemple.test/admin" });
        await Subscribe(first, Browser);
        var id = await Subscribe(second, Browser);
        Assert.False((await _api.Read(first, Settings)).GetProperty("hasPush").GetBoolean());

        // Un autre compte ne peut pas couper cet appareil.
        await _api.Expect(HttpStatusCode.NoContent, first, HttpMethod.Delete, $"/api/v1/me/push-subscriptions/{id}");
        Assert.True((await _api.Read(second, Settings)).GetProperty("hasPush").GetBoolean());

        for (var i = 0; i < 6; i++)
        {
            _api.Time.Advance(TimeSpan.FromSeconds(1));
            await Subscribe(first, $"{Browser}-{i}");
        }

        var kept = await _api.Db(db => db.PushSubscriptions.Where(s => s.Endpoint != Browser).OrderBy(s => s.CreatedAt)
            .Select(s => s.Endpoint).ToListAsync(TestContext.Current.CancellationToken));
        Assert.Equal(Enumerable.Range(1, 5).Select(i => $"{Browser}-{i}"), kept);
    }

    private readonly Commands _commands = new();

    private void Configure(IServiceCollection services)
    {
        services.ConfigureDbContext<CvIaDbContext>(options => options.AddInterceptors(_commands));
        services.RemoveAll<IJobSearchProvider>();
        services.AddSingleton<IJobSearchProvider>(_provider);
        services.RemoveAll<INoticePush>();
        services.AddSingleton<INoticePush>(_push);
        services.RemoveAll<INoticeMailer>();
        services.AddSingleton<INoticeMailer>(_mailer);
    }

    private static object Alert(string job = "Comptable", string contractType = "", string minLevel = "close") =>
        new { job, town = "Douala", contractType, minLevel };

    private async Task<Guid> Save(string access, object alert, Guid? id = null)
    {
        var alertId = id ?? Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, $"{Alerts}/{alertId}", alert);
        return alertId;
    }

    private async Task<Guid> Subscribe(string access, string endpoint)
    {
        var id = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Put, $"/api/v1/me/push-subscriptions/{id}", new { endpoint });
        return id;
    }

    private Task<int> Round() => _api.Factory.Services.GetRequiredService<DailyNoticeRunner>().RunOnce(TestContext.Current.CancellationToken);

    private async Task Find(Guid userId)
    {
        await using var scope = _api.Factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AlertOfferFinder>().Run(userId, TestContext.Current.CancellationToken);
    }

    private List<(string Method, object?[] Arguments)> Rankings =>
        [.. ((InterruptibleCvAssistant)_api.Factory.Services.GetRequiredService<ICvAssistant>()).Calls
            .Where(call => call.Method == nameof(ICvAssistant.RankOffers))];

    private static List<JsonElement> Offers(JsonElement mine) => [.. mine.GetProperty("offers").EnumerateArray()];

    private static (int Offers, int Credits) Others(JsonElement alert) =>
        (alert.GetProperty("others").GetProperty("offers").GetInt32(), alert.GetProperty("others").GetProperty("credits").GetInt32());

    private Task<long> Obtained() => _api.Db(db => db.Database
        .SqlQuery<long>($"""SELECT count(*) AS "Value" FROM obtained_postings WHERE fingerprint NOT LIKE 'copy:%'""")
        .SingleAsync(TestContext.Current.CancellationToken));

    private async Task<string> Candidate(string number = "612345678", int credits = 0)
    {
        var access = await _api.SignUpWithGlobalCv(number);
        if (credits > 0)
        {
            await _api.Sql($"UPDATE credit_balances SET available = {credits}, offered = 0 WHERE user_id = '{await _api.UserId(access)}'");
        }

        return access;
    }

    /// <summary>Des annonces de comptable à Douala, entrées dans notre base la nuit dite.</summary>
    private Task Postings(
        int count, string title, string body = "Corps", DateOnly? addedOn = null, string contract = "cdi", string trade = "2411",
        string? url = null) =>
        _api.NightPostings(count, title, addedOn ?? Today, body, contract, trade, url);

    private static JobOfferSheet Sheet(string title, DateOnly? deadline) => new(
        title, "Boutique Exemple", "Douala", "cdi", ["Tenir la caisse sur Sage"], ["Sage"], "", "", "fr", deadline,
        new JobOfferContact("rh@exemple.test", "", ""));

    /// <summary>Une offre du candidat, déjà lue.</summary>
    private async Task<Guid> Offer(string access, string title, DateOnly deadline)
    {
        var userId = await _api.UserId(access);
        var id = Guid.CreateVersion7();
        await _api.Db(async db =>
        {
            db.JobOffers.Add(new JobOfferRecord { Id = id, UserId = userId, Source = "text", CreatedAt = _api.Time.GetUtcNow() });
            db.JobOfferSheets.Add(new JobOfferSheetRecord
            {
                OfferId = id,
                UserId = userId,
                Sheet = JobOfferSheetJson.Serialize(Sheet(title, deadline)),
                Language = "fr",
                UpdatedAt = _api.Time.GetUtcNow(),
            });
            return await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        });
        return id;
    }

    private async Task Applied(string access, Guid offerId)
    {
        var userId = await _api.UserId(access);
        await _api.Db(async db =>
        {
            db.JobApplications.Add(new JobApplicationRecord { Id = Guid.CreateVersion7(), UserId = userId, OfferId = offerId, CreatedAt = _api.Time.GetUtcNow() });
            return await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        });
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

    private sealed class CountingProvider : IJobSearchProvider
    {
        public int Count { get; private set; }

        public Task<IReadOnlyList<FoundPosting>> Find(JobSearchQuery query, CancellationToken cancellationToken)
        {
            Count++;
            return Task.FromResult<IReadOnlyList<FoundPosting>>([]);
        }
    }

    private sealed class RecordingPush : INoticePush
    {
        public string? PublicKey => "cle-publique";

        public List<string> Sent { get; } = [];

        public PushDelivery Delivery { get; set; } = PushDelivery.Sent;

        public Task<PushDelivery> Send(string endpoint, CancellationToken cancellationToken)
        {
            Sent.Add(endpoint);
            return Task.FromResult(Delivery);
        }
    }

    private sealed class RecordingMailer : INoticeMailer
    {
        public List<NoticeEmail> Sent { get; } = [];

        public Task<bool> Send(NoticeEmail email, CancellationToken cancellationToken)
        {
            Sent.Add(email);
            return Task.FromResult(true);
        }
    }
}