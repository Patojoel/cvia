using System.Net;
using System.Text.Json;

using CvIa.Application.Cv.Ports;
using CvIa.Application.JobOffers;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Notifications.Ports;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Infrastructure.JobApplications;
using CvIa.Infrastructure.JobApplications.Persistence;
using CvIa.Infrastructure.JobOffers.Persistence;
using CvIa.Infrastructure.JobSearches.Providers;
using CvIa.Infrastructure.Notifications.Daily;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// UC-103 et UC-104 en E2E : créer une alerte, recevoir ses offres une fois par jour, être rappelé avant une date limite. Fournisseur et assistant
/// scriptés ; les notifications et les e-mails sont gardés par des fakes. Le test lance lui-même le tour du jour.
/// </summary>
public sealed class JobAlertsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Alerts = "/api/v1/me/job-alerts";
    private const string Settings = "/api/v1/me/notifications";
    private const string Browser = "https://fcm.googleapis.com/fcm/send/telephone-awa";

    private static readonly DateTimeOffset Start = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    private readonly RecordingPush _push = new();
    private readonly RecordingMailer _mailer = new();
    private readonly CountingProvider _provider = new(new ScriptedJobSearchProvider(new FakeTimeProvider(Start)));
    private CandidateApi _api = null!;

    public async ValueTask InitializeAsync() => _api = await CandidateApi.Start(postgres, Start, Configure);

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC103_the_offers_of_the_day_are_listed_and_sent_once()
    {
        var access = await _api.SignUpWithGlobalCv();
        await _api.VerifyEmail(access, "awa@exemple.test");
        await Save(access, Alert());

        Assert.Equal(1, await Round());

        var offers = (await _api.Read(access, Alerts)).GetProperty("offers");
        Assert.Equal(["Aide-comptable:very_close", "Agent administratif:close"], offers.EnumerateArray().Select(o => $"{o.GetProperty("title")}:{o.GetProperty("level")}"));
        var mail = Assert.Single(_mailer.Sent);
        Assert.Equal(("awa@exemple.test", 2, "http://localhost:5173/app/alerts"), (mail.Address, mail.Offers.Count, mail.Link));

        // Un seul message par jour ; demain, les mêmes annonces ne reviennent pas.
        Assert.Equal(0, await Round());
        _api.Time.Advance(TimeSpan.FromDays(1));
        Assert.Equal(0, await Round());
        Assert.Single(_mailer.Sent);
    }

    [Fact]
    public async Task UC103_R4_the_wanted_closeness_shows_or_hides_the_offers_already_found()
    {
        var access = await _api.SignUpWithGlobalCv();
        var id = await Save(access, Alert(minLevel: "very_close"));
        await Round();
        Assert.Equal(1, (await _api.Read(access, Alerts)).GetProperty("offers").GetArrayLength());

        await Save(access, Alert(minLevel: "close"), id);

        Assert.Equal(2, (await _api.Read(access, Alerts)).GetProperty("offers").GetArrayLength());
    }

    [Fact]
    public async Task UC103_R3_two_accounts_with_the_same_alert_share_one_search()
    {
        var first = await _api.SignUpWithGlobalCv();
        var second = await _api.SignUpWithGlobalCv("677777777");
        await Save(first, Alert());
        await Save(second, Alert(job: "aide comptable"));

        await Round();

        Assert.Equal(1, _provider.Count);
        Assert.Equal(2, (await _api.Read(second, Alerts)).GetProperty("offers").GetArrayLength());
    }

    [Fact]
    public async Task UC103_R3_an_offer_read_on_a_public_site_serves_others_and_a_private_link_never_does()
    {
        var access = await _api.SignUpWithGlobalCv();
        _provider.IsDown = true;
        await Save(access, Alert());
        await Read("https://minajobs.net/offre/1", "Aide-comptable", deadline: null);
        await Read("https://minajobs.net/offre/2", "Aide-comptable confirmé", deadline: new DateOnly(2026, 12, 24));
        await Read("https://docs.google.com/document/d/abc", "Aide-comptable privé", deadline: null);

        await Round();

        var offer = Assert.Single((await _api.Read(access, Alerts)).GetProperty("offers").EnumerateArray());
        Assert.Equal(("Aide-comptable", "minajobs.net"), (offer.GetProperty("title").GetString(), offer.GetProperty("source").GetString()));
        var kept = await _api.Db(db => db.JobAlertOffers.Select(o => o.Posting).SingleAsync(TestContext.Current.CancellationToken));
        Assert.DoesNotContain("rh@exemple.test", kept, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC103_R3_an_account_pays_for_one_search_a_day_whatever_its_alerts()
    {
        var access = await _api.SignUpWithGlobalCv();
        await Save(access, Alert(job: "Aide-comptable"));
        await Save(access, Alert(job: "Caissier"));

        await Round();
        Assert.Equal(1, _provider.Count);

        // Le lendemain, c'est le tour de l'autre alerte ; la première sert encore.
        _api.Time.Advance(TimeSpan.FromDays(1));
        await Round();
        Assert.Equal(2, _provider.Count);
        _api.Time.Advance(TimeSpan.FromDays(1));
        await Round();
        Assert.Equal(2, _provider.Count);
    }

    [Fact]
    public async Task UC103_R3_a_search_that_fails_counts_in_the_budget_of_the_day()
    {
        _provider.IsDown = true;
        var first = await _api.SignUpWithGlobalCv();
        var second = await _api.SignUpWithGlobalCv("677777777");
        await Save(first, Alert());
        await Save(second, Alert());

        await Round();

        Assert.Equal(1, _provider.Count);
        Assert.Equal(1, await _api.Db(db => db.AlertSearches.CountAsync(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task UC103_the_assistant_down_means_nothing_new_today_and_never_a_made_up_closeness()
    {
        var access = await _api.SignUpWithGlobalCv();
        await _api.VerifyEmail(access, "awa@exemple.test");
        await Save(access, Alert());
        _api.BreakAssistant(nameof(ICvAssistant.RankOffers));

        Assert.Equal(0, await Round());

        Assert.Equal(0, (await _api.Read(access, Alerts)).GetProperty("offers").GetArrayLength());
        Assert.Empty(_mailer.Sent);
    }

    [Fact]
    public async Task UC103_R6_an_offer_received_becomes_an_offer_of_the_candidate_for_free()
    {
        var access = await _api.SignUpWithGlobalCv();
        var other = await _api.SignUpWithGlobalCv("677777777");
        await Save(access, Alert());
        await Round();
        var balance = await _api.Balance(access);
        var id = (await _api.Read(access, Alerts)).GetProperty("offers")[0].GetProperty("id").GetGuid();

        await _api.Refused(HttpStatusCode.NotFound, "JOB_ALERT_NOT_FOUND", other, HttpMethod.Post, $"{Alerts}/offers/{id}/offer");
        var opened = await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Alerts}/offers/{id}/offer");
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Alerts}/offers/{id}/offer");

        Assert.Equal(id, opened.GetProperty("offerId").GetGuid());
        Assert.Equal(balance, await _api.Balance(access));
        Assert.True((await _api.Read(access, Alerts)).GetProperty("offers")[0].GetProperty("isOpened").GetBoolean());
    }

    [Fact]
    public async Task UC103_an_alert_belongs_to_its_account_and_stopping_it_removes_its_offers()
    {
        var access = await _api.SignUpWithGlobalCv();
        var other = await _api.SignUpWithGlobalCv("677777777");
        var id = await Save(access, Alert());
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
        var gone = await _api.SignUpWithGlobalCv();
        await Save(gone, Alert());
        var userId = await _api.UserId(gone);
        await _api.Sql($"INSERT INTO user_deletions (user_id, requested_at, confirmed_by) VALUES ('{userId}', now(), 'sms')");
        await Round();
        Assert.Equal(0, _provider.Count);

        var asleep = await _api.SignUpWithGlobalCv("677777777");
        await Save(asleep, Alert());
        _api.Time.Advance(TimeSpan.FromHours(12));
        await Round();
        Assert.Equal(0, _provider.Count);

        _api.Time.Advance(TimeSpan.FromDays(31) - TimeSpan.FromHours(12));
        await Round();
        Assert.Equal(0, _provider.Count);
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

    [Fact]
    public async Task UC103_R3_a_search_that_breaks_is_counted_and_not_paid_again_at_the_next_round()
    {
        var access = await _api.SignUpWithGlobalCv();
        await Save(access, Alert());
        _provider.IsBroken = true;

        await Round();
        _api.Time.Advance(TimeSpan.FromMinutes(15));
        await Round();

        Assert.Equal(1, _provider.Count);
    }

    [Fact]
    public async Task UC103_offers_searches_and_notices_leave_after_30_days()
    {
        var access = await _api.SignUpWithGlobalCv();
        await Save(access, Alert());
        await Round();
        _api.Time.Advance(TimeSpan.FromDays(31));

        await _api.Factory.Services.GetRequiredService<ExpiredContactsPurger>().RunOnce(TestContext.Current.CancellationToken);

        Assert.Equal((0, 0, 0, 1), await _api.Db(async db => (
            await db.JobAlertOffers.CountAsync(TestContext.Current.CancellationToken),
            await db.AlertSearches.CountAsync(TestContext.Current.CancellationToken),
            await db.DailyNotices.CountAsync(TestContext.Current.CancellationToken),
            await db.JobAlerts.CountAsync(TestContext.Current.CancellationToken))));
    }

    private void Configure(IServiceCollection services)
    {
        services.RemoveAll<IJobSearchProvider>();
        services.AddSingleton<IJobSearchProvider>(_provider);
        services.RemoveAll<INoticePush>();
        services.AddSingleton<INoticePush>(_push);
        services.RemoveAll<INoticeMailer>();
        services.AddSingleton<INoticeMailer>(_mailer);
    }

    private static object Alert(string job = "Aide-comptable", string contractType = "", string minLevel = "close") =>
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

    /// <summary>Un lien d'annonce lu pour un autre candidat.</summary>
    private Task<int> Read(string url, string title, DateOnly? deadline) => _api.Db(async db =>
    {
        db.JobOfferLinkReadings.Add(new JobOfferLinkReadingRecord
        {
            Id = Guid.CreateVersion7(),
            UrlHash = JobOfferLinks.Hash(url),
            Url = url,
            Sheet = JobOfferSheetJson.Serialize(Sheet(title, deadline)),
            Language = "fr",
            ReadAt = _api.Time.GetUtcNow(),
        });
        return await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    });

    private sealed class CountingProvider(IJobSearchProvider inner) : IJobSearchProvider
    {
        public int Count { get; private set; }

        public bool IsDown { get; set; }

        /// <summary>Une panne que personne n'attend, après que le fournisseur a été payé.</summary>
        public bool IsBroken { get; set; }

        public int MonthlySearches => inner.MonthlySearches;

        public Task<IReadOnlyList<FoundPosting>> Find(JobSearchQuery query, CancellationToken cancellationToken)
        {
            Count++;
            if (IsBroken)
            {
                throw new InvalidOperationException("panne imprévue");
            }

            return IsDown ? throw new JobSearchUnavailable() : inner.Find(query, cancellationToken);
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