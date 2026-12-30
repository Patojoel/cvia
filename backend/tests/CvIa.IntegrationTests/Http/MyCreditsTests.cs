using System.Net;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-020 et UC-021 en E2E : l'inscription par numéro, le relais, puis le solde et l'historique lus par <c>GET /me/credits</c>.</summary>
public sealed class MyCreditsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string CreditsUrl = "/api/v1/me/credits";
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private readonly RecordingOtpSender _otp = new();
    private readonly FakeTimeProvider _time = new(Start);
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
            // Le test livre l'outbox lui-même, au moment voulu : le relais de fond ne doit pas le devancer.
            services.RemoveAll<IHostedService>();
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task S1_S6_R7_R9_a_new_account_sees_its_5_welcome_credits_once_the_announcement_is_delivered()
    {
        var access = await SignUp();

        var before = await Credits(access);
        Assert.Equal(0, before.GetProperty("balance").GetInt32());
        Assert.Empty(before.GetProperty("entries").EnumerateArray());

        await Relay();

        var after = await Credits(access);
        Assert.Equal(5, after.GetProperty("balance").GetInt32());
        var entry = Assert.Single(after.GetProperty("entries").EnumerateArray());
        Assert.Equal("welcome_bonus", entry.GetProperty("kind").GetString());
        Assert.Equal(5, entry.GetProperty("amount").GetInt32());
        Assert.Equal(Start, entry.GetProperty("createdAt").GetDateTimeOffset());
        Assert.Equal(new DateTimeOffset(2027, 3, 21, 10, 0, 0, TimeSpan.Zero), entry.GetProperty("expiresAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task S7_R8_another_account_sees_only_its_own_credits()
    {
        await SignUp();
        await Relay();

        // Un autre compte, réel (UC-010 R4 : un jeton d'un compte absent est refusé), dont les crédits n'ont pas encore été relayés.
        var other = await Credits(await SignUp("655555555"));

        Assert.Equal(0, other.GetProperty("balance").GetInt32());
        Assert.Empty(other.GetProperty("entries").EnumerateArray());
    }

    [Fact]
    public async Task R8_the_credits_are_read_only_by_a_signed_in_user()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        using var response = await client.GetAsync(CreditsUrl, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // --- Mise en place ---

    private async Task<string> SignUp(string nationalNumber = "612345678")
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Json("/api/v1/auth/otp/request",
            $$"""{"countryCode":"CM","nationalNumber":"{{nationalNumber}}","channel":"whatsapp","uiLanguage":"fr","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""");
        using var requested = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
        var device = requested.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_device=", StringComparison.Ordinal)).Split(';')[0];

        using var verify = Json("/api/v1/auth/otp/verify", $$"""{"phoneNumber":"+237{{nationalNumber}}","code":"{{_otp.Sent[^1].Code}}"}""");
        verify.Headers.Add("Cookie", device);
        using var verified = await client.SendAsync(verify, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        var access = verified.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_at=", StringComparison.Ordinal)).Split(';')[0];
        return access["cvia_at=".Length..];
    }

    private async Task Relay()
    {
        var handled = await _factory.Services.GetRequiredService<OutboxProcessor>().ProcessBatch(TestContext.Current.CancellationToken);
        Assert.Equal(2, handled); // UserRegistered et PhoneNumberVerified
    }

    private async Task<JsonElement> Credits(string access)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, CreditsUrl);
        request.Headers.Add("Cookie", $"cvia_at={access}");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.Clone();
    }

    private static HttpRequestMessage Json(string url, string json)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };
        request.Headers.Add("X-CvIa-Request", "1");
        return request;
    }
}