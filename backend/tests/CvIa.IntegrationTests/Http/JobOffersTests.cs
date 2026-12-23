using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.Application.JobOffers.Ports;
using CvIa.Domain.JobOffers.Errors;
using CvIa.Infrastructure.Ai.Jobs;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// UC-050, UC-051 et UC-053 en E2E : une offre donnée par son texte ou son image, lue gratuitement en tâche de fond par le lecteur scripté,
/// puis corrigée. Le worker est arrêté : le test lance lui-même ses tours.
/// </summary>
public sealed class JobOffersTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);

    private const string OfferText = """
        Comptable confirmé
        Entreprise : Sotrac
        Lieu : Douala
        La société recrute un comptable pour son siège.
        - Tenir la comptabilité générale
        - Préparer les déclarations fiscales
        Compétences : Sage, Excel, fiscalité
        Diplôme : Licence en comptabilité
        Expérience : 3 ans
        Date limite : 2027-01-15
        """;

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];

    private readonly RecordingOtpSender _otp = new();
    private readonly FakeTimeProvider _time = new(Start);
    private readonly FakePageFetcher _pages = new();
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        var connectionString = await postgres.CreateMigratedDatabase();
        _factory = new CvIaApiFactory(connectionString, configureServices: services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_otp);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_time);
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IJobOfferPageFetcher>();
            services.AddSingleton<IJobOfferPageFetcher>(_pages);
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task UC050_a_pasted_offer_is_read_for_free_into_its_sheet()
    {
        var access = await SignUp();
        await Relay();
        var balance = await Balance(access);
        var offerId = Guid.CreateVersion7();

        using var submitted = await Submit(access, offerId, OfferText);
        Assert.Equal(HttpStatusCode.Accepted, submitted.StatusCode);
        Assert.Equal("reading", (await Offer(access, offerId)).GetProperty("status").GetString());

        Assert.Equal(1, await RunJobs());

        var offer = await Offer(access, offerId);
        Assert.Equal("ready", offer.GetProperty("status").GetString());
        Assert.Equal("text", offer.GetProperty("source").GetString());
        var sheet = offer.GetProperty("sheet");
        Assert.Equal("Comptable confirmé", sheet.GetProperty("title").GetString());
        Assert.Equal("Sotrac", sheet.GetProperty("company").GetString());
        Assert.Equal(["Sage", "Excel", "fiscalité"], sheet.GetProperty("skills").EnumerateArray().Select(s => s.GetString()));
        Assert.Equal(2, sheet.GetProperty("missions").GetArrayLength());
        Assert.Equal("fr", sheet.GetProperty("language").GetString());
        Assert.Equal("2027-01-15", sheet.GetProperty("deadline").GetString());
        Assert.Equal(balance, await Balance(access));
    }

    [Fact]
    public async Task UC050_R8_a_text_that_is_not_an_offer_ends_in_NOT_A_JOB_OFFER_without_retry()
    {
        var access = await SignUp();
        var offerId = Guid.CreateVersion7();
        using var submitted = await Submit(access, offerId, "Menu du jour : ndolé, poulet DG, plantain frit, jus de foléré. " + new string('.', 60));
        Assert.Equal(HttpStatusCode.Accepted, submitted.StatusCode);

        await RunJobs();

        var offer = await Offer(access, offerId);
        Assert.Equal("failed", offer.GetProperty("status").GetString());
        Assert.Equal("NOT_A_JOB_OFFER", offer.GetProperty("errorCode").GetString());
        Assert.Equal(JsonValueKind.Null, offer.GetProperty("sheet").ValueKind);
    }

    [Fact]
    public async Task UC050_R2_a_text_too_short_is_refused_before_any_reading()
    {
        var access = await SignUp();

        using var refused = await Submit(access, Guid.CreateVersion7(), "On recrute un comptable.");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Equal("JOB_OFFER_TEXT_TOO_SHORT", (await Body(refused)).GetProperty("code").GetString());
        Assert.Equal(0, await RunJobs());
    }

    [Fact]
    public async Task UC050_R6_the_21st_offer_of_24_hours_is_refused_then_allowed_the_next_day()
    {
        var access = await SignUp();
        for (var i = 0; i < 20; i++)
        {
            using var accepted = await Submit(access, Guid.CreateVersion7(), OfferText);
            Assert.Equal(HttpStatusCode.Accepted, accepted.StatusCode);
        }

        using var refused = await Submit(access, Guid.CreateVersion7(), OfferText);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Equal("JOB_OFFER_DAILY_LIMIT", (await Body(refused)).GetProperty("code").GetString());

        _time.Advance(TimeSpan.FromHours(24) + TimeSpan.FromMinutes(1));
        access = await SignUp(); // même numéro, même compte : la session de la veille a expiré
        using var nextDay = await Submit(access, Guid.CreateVersion7(), OfferText);
        Assert.Equal(HttpStatusCode.Accepted, nextDay.StatusCode);
    }

    [Fact]
    public async Task UC050_the_same_id_sent_again_gives_the_same_offer_and_another_account_cannot_take_it()
    {
        var access = await SignUp();
        var other = await SignUp("698765432");
        var offerId = Guid.CreateVersion7();

        using var first = await Submit(access, offerId, OfferText);
        using var again = await Submit(access, offerId, OfferText);
        Assert.Equal((await Body(first)).GetProperty("jobId").GetString(), (await Body(again)).GetProperty("jobId").GetString());

        using var taken = await Submit(other, offerId, OfferText);
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.Equal(1, await RunJobs());
    }

    [Fact]
    public async Task UC050_ownership_another_account_never_reads_nor_corrects_an_offer()
    {
        var access = await SignUp();
        var other = await SignUp("698765432");
        var offerId = Guid.CreateVersion7();
        using var submitted = await Submit(access, offerId, OfferText);
        await RunJobs();

        using var read = await Send(other, HttpMethod.Get, $"/api/v1/me/job-offers/{offerId}");
        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Equal("JOB_OFFER_NOT_FOUND", (await Body(read)).GetProperty("code").GetString());
        using var corrected = await Send(other, HttpMethod.Put, $"/api/v1/me/job-offers/{offerId}/sheet", Correction(0, "Orange"));
        Assert.Equal(HttpStatusCode.NotFound, corrected.StatusCode);
    }

    [Fact]
    public async Task UC051_a_screenshot_is_read_by_the_vision_reader_and_another_file_is_refused()
    {
        var access = await SignUp();
        var offerId = Guid.CreateVersion7();

        using var submitted = await Upload(access, "/api/v1/me/job-offers/images", "image", Png, fields: new() { ["id"] = offerId.ToString() });
        Assert.Equal(HttpStatusCode.Accepted, submitted.StatusCode);
        await RunJobs();
        var offer = await Offer(access, offerId);
        Assert.Equal("ready", offer.GetProperty("status").GetString());
        Assert.Equal("image", offer.GetProperty("source").GetString());

        using var pdf = await Upload(access, "/api/v1/me/job-offers/images", "image", "%PDF-1.7"u8.ToArray(),
            fields: new() { ["id"] = Guid.CreateVersion7().ToString() });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, pdf.StatusCode);
        Assert.Equal("JOB_OFFER_IMAGE_NOT_SUPPORTED", (await Body(pdf)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task UC053_the_sheet_is_corrected_with_the_version_read_and_a_stale_version_conflicts()
    {
        var access = await SignUp();
        var offerId = Guid.CreateVersion7();
        using var submitted = await Submit(access, offerId, OfferText);

        using var tooEarly = await Send(access, HttpMethod.Put, $"/api/v1/me/job-offers/{offerId}/sheet", Correction(0, "Orange"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, tooEarly.StatusCode);
        Assert.Equal("JOB_OFFER_NOT_READY", (await Body(tooEarly)).GetProperty("code").GetString());

        await RunJobs();
        var version = (await Offer(access, offerId)).GetProperty("version").GetInt32();
        using var corrected = await Send(access, HttpMethod.Put, $"/api/v1/me/job-offers/{offerId}/sheet", Correction(version, "Orange"));
        Assert.Equal(HttpStatusCode.OK, corrected.StatusCode);
        Assert.Equal("Orange", (await Offer(access, offerId)).GetProperty("sheet").GetProperty("company").GetString());

        using var stale = await Send(access, HttpMethod.Put, $"/api/v1/me/job-offers/{offerId}/sheet", Correction(version, "MTN"));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
    }

    [Fact]
    public async Task UC054_the_match_is_free_lists_present_and_missing_skills_and_follows_the_corrected_sheet()
    {
        var access = await SignUp();
        var offerId = Guid.CreateVersion7();
        using var submitted = await Submit(access, offerId, OfferText);
        await RunJobs();

        using var noCv = await Send(access, HttpMethod.Get, $"/api/v1/me/job-offers/{offerId}/match");
        Assert.Equal(HttpStatusCode.NotFound, noCv.StatusCode);
        Assert.Equal("GLOBAL_CV_NOT_FOUND", (await Body(noCv)).GetProperty("code").GetString());

        await CreateGlobalCv(access);
        var balance = await Balance(access);
        var match = await Match(access, offerId);
        Assert.Equal(["Sage", "Excel"], match.GetProperty("present").EnumerateArray().Select(s => s.GetString()));
        Assert.Equal(["fiscalité"], match.GetProperty("missing").EnumerateArray().Select(s => s.GetString()));
        Assert.Equal(63, match.GetProperty("score").GetInt32()); // 2/3 des compétences (53) + « comptable » sur « comptable confirmé » (10)

        var version = (await Offer(access, offerId)).GetProperty("version").GetInt32();
        using var corrected = await Send(access, HttpMethod.Put, $"/api/v1/me/job-offers/{offerId}/sheet", Correction(version, "Sotrac"));
        Assert.Equal(100, (await Match(access, offerId)).GetProperty("score").GetInt32());
        Assert.Equal(balance, await Balance(access));
    }

    [Fact]
    public async Task UC052_a_link_is_read_once_then_reused_at_once_by_another_candidate()
    {
        _pages.Pages["https://emploi.cm/offres/42"] = OfferText;
        var first = await SignUp();
        var firstOffer = Guid.CreateVersion7();

        using var submitted = await SubmitLink(first, firstOffer, "https://Emploi.cm/offres/42/?utm_source=whatsapp#apply");
        Assert.Equal(HttpStatusCode.Accepted, submitted.StatusCode);
        Assert.Equal(1, await RunJobs());
        Assert.Equal(["https://emploi.cm/offres/42"], _pages.Fetched);
        var read = await Offer(first, firstOffer);
        Assert.Equal("ready", read.GetProperty("status").GetString());
        Assert.Equal("link", read.GetProperty("source").GetString());
        Assert.Equal("Sotrac", read.GetProperty("sheet").GetProperty("company").GetString());

        var second = await SignUp("698765432");
        var secondOffer = Guid.CreateVersion7();
        using var reused = await SubmitLink(second, secondOffer, "https://emploi.cm/offres/42");
        Assert.Equal(HttpStatusCode.Created, reused.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await Body(reused)).GetProperty("jobId").ValueKind);
        Assert.Equal(0, await RunJobs());
        Assert.Single(_pages.Fetched);
        Assert.Equal("ready", (await Offer(second, secondOffer)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task UC052_a_reading_older_than_30_days_is_fetched_again()
    {
        _pages.Pages["https://emploi.cm/offres/42"] = OfferText;
        var access = await SignUp();
        using (await SubmitLink(access, Guid.CreateVersion7(), "https://emploi.cm/offres/42"))
        {
            await RunJobs();
        }

        _time.Advance(TimeSpan.FromDays(31));
        access = await SignUp();
        using var again = await SubmitLink(access, Guid.CreateVersion7(), "https://emploi.cm/offres/42");
        Assert.Equal(HttpStatusCode.Accepted, again.StatusCode);
        Assert.Equal(1, await RunJobs());
        Assert.Equal(2, _pages.Fetched.Count);
    }

    [Theory]
    [InlineData("ftp://emploi.cm/offre")]
    [InlineData("file:///etc/passwd")]
    [InlineData("https://user:secret@emploi.cm/offre")]
    [InlineData("pas un lien")]
    public async Task UC052_refuses_a_link_that_is_not_a_public_web_page(string url)
    {
        var access = await SignUp();

        using var refused = await SubmitLink(access, Guid.CreateVersion7(), url);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Equal("JOB_OFFER_LINK_INVALID", (await Body(refused)).GetProperty("code").GetString());
        Assert.Empty(_pages.Fetched);
    }

    [Fact]
    public async Task UC052_an_unreadable_page_fails_with_a_message_that_suggests_a_capture()
    {
        var access = await SignUp();
        var offerId = Guid.CreateVersion7();

        using (await SubmitLink(access, offerId, "https://protege.cm/offre"))
        {
            await RunJobs();
        }

        var offer = await Offer(access, offerId);
        Assert.Equal("failed", offer.GetProperty("status").GetString());
        Assert.Equal("JOB_OFFER_LINK_UNREADABLE", offer.GetProperty("errorCode").GetString());
    }

    private Task<HttpResponseMessage> SubmitLink(string access, Guid offerId, string url) =>
        Send(access, HttpMethod.Post, "/api/v1/me/job-offers/links", JsonSerializer.Serialize(new { id = offerId, url }));

    /// <summary>Les pages connues rendent leur texte ; toute autre est illisible. Retient les adresses lues.</summary>
    private sealed class FakePageFetcher : IJobOfferPageFetcher
    {
        public Dictionary<string, string> Pages { get; } = [];

        public List<string> Fetched { get; } = [];

        public Task<string> FetchText(string url, CancellationToken cancellationToken)
        {
            Fetched.Add(url);
            return Pages.TryGetValue(url, out var text) ? Task.FromResult(text) : throw new JobOfferLinkUnreadable();
        }
    }

    private async Task<JsonElement> Match(string access, Guid offerId)
    {
        using var match = await Send(access, HttpMethod.Get, $"/api/v1/me/job-offers/{offerId}/match");
        Assert.Equal(HttpStatusCode.OK, match.StatusCode);
        return await Body(match);
    }

    private async Task CreateGlobalCv(string access)
    {
        await Relay();
        using var saved = await Send(access, HttpMethod.Put, "/api/v1/me/cv/draft", """
            {"document":{"identity":{"fullName":"Awa Ngono","headline":"Comptable","city":"Douala","phone":"","email":""},
            "summary":"","experiences":[{"title":"Aide-comptable","company":"Sotraco","city":"Douala","start":"2022-01","end":"",
            "missions":["Saisie des factures"]}],"educations":[],"skills":["Sage","Excel"],
            "languages":[],"projects":[],"volunteering":[],"interests":[]},"step":"skills"}
            """);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        using var completed = await Send(access, HttpMethod.Post, "/api/v1/me/cv/draft/complete", key: "compose-offer");
        Assert.Equal(HttpStatusCode.Accepted, completed.StatusCode);
        Assert.Equal(1, await RunJobs());
    }

    private static string Correction(int version, string company) => $$"""
        {"version":{{version}},"title":"Comptable","company":"{{company}}","location":"Douala","contractType":"cdi",
         "missions":["Tenir la comptabilité"],"skills":["Sage"],"education":"","experience":"","language":"fr","deadline":null}
        """;

    private Task<HttpResponseMessage> Submit(string access, Guid offerId, string text) =>
        Send(access, HttpMethod.Post, "/api/v1/me/job-offers", JsonSerializer.Serialize(new { id = offerId, text }));

    private async Task<JsonElement> Offer(string access, Guid offerId)
    {
        using var offer = await Send(access, HttpMethod.Get, $"/api/v1/me/job-offers/{offerId}");
        Assert.Equal(HttpStatusCode.OK, offer.StatusCode);
        return await Body(offer);
    }

    private async Task<string> SignUp(string nationalNumber = "612345678", CvIaApiFactory? factory = null)
    {
        using var client = (factory ?? _factory).CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Request(null, HttpMethod.Post, "/api/v1/auth/otp/request",
            $$"""{"countryCode":"CM","nationalNumber":"{{nationalNumber}}","channel":"sms","uiLanguage":"fr","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""");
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

    private async Task<HttpResponseMessage> Upload(
        string access, string url, string field, byte[] content, string? key = null, Dictionary<string, string>? fields = null)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Request(access, HttpMethod.Post, url);
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, field, "upload.bin");
        foreach (var (name, value) in fields ?? [])
        {
            form.Add(new StringContent(value), name);
        }

        request.Content = form;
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