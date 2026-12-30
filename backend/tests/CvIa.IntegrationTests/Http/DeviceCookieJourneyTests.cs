using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// Les parcours à code avec un client qui gère lui-même ses cookies, comme un navigateur : aucun cookie écrit à la main, donc un
/// chemin de cookie trop étroit se voit.
/// </summary>
public sealed class DeviceCookieJourneyTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Number = "612345678";
    private const string E164 = "+237612345678";

    private readonly RecordingOtpSender _otp = new();
    private readonly ConfigurableGoogleIdentityProvider _google = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero));
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync() =>
        _factory = new CvIaApiFactory(await postgres.CreateMigratedDatabase(), configureServices: services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_otp);
            services.RemoveAll<IGoogleIdentityProvider>();
            services.AddSingleton<IGoogleIdentityProvider>(_google);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_time);
        });

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task UC010_a_browser_signs_in_then_deletes_its_account_with_the_code()
    {
        using var browser = Browser();
        await Post(browser, "/api/v1/auth/otp/request", new
        {
            countryCode = "CM",
            nationalNumber = Number,
            channel = "whatsapp",
            uiLanguage = "fr",
            termsVersion = CvIaApiFactory.TermsVersion,
        });
        await Post(browser, "/api/v1/auth/otp/verify", new { phoneNumber = E164, code = _otp.Sent[^1].Code });
        _time.Advance(TimeSpan.FromMinutes(2));

        await Post(browser, "/api/v1/me/deletion/code", new { channel = "whatsapp" });
        var deleted = await Post(browser, "/api/v1/me/deletion", new { code = _otp.Sent[^1].Code });

        Assert.True(deleted.TryGetProperty("purgeAfter", out _));
    }

    [Fact]
    public async Task UC012_a_browser_signed_in_with_Google_adds_its_number_with_the_code()
    {
        using var browser = Browser();
        var start = await browser.GetAsync(
            new Uri($"/api/v1/auth/google/start?country=CM&language=fr&termsVersion={CvIaApiFactory.TermsVersion}", UriKind.Relative),
            TestContext.Current.CancellationToken);
        var callback = start.Headers.Location!;
        using var landing = await browser.GetAsync(new Uri(callback.PathAndQuery, UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Found, landing.StatusCode);
        start.Dispose();

        await Post(browser, "/api/v1/me/phone-number/code", new { countryCode = "CM", nationalNumber = Number, channel = "whatsapp" });
        using var added = await browser.PutAsJsonAsync(
            new Uri("/api/v1/me/phone-number", UriKind.Relative), new { phoneNumber = E164, code = _otp.Sent[^1].Code },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, added.StatusCode);
    }

    private HttpClient Browser()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true,
            AllowAutoRedirect = false,
        });
        client.DefaultRequestHeaders.Add("X-CvIa-Request", "1");
        return client;
    }

    private static async Task<JsonElement> Post(HttpClient browser, string url, object body)
    {
        using var response = await browser.PostAsJsonAsync(new Uri(url, UriKind.Relative), body, TestContext.Current.CancellationToken);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url} : {(int)response.StatusCode} {text}");
        return JsonDocument.Parse(text).RootElement.Clone();
    }
}