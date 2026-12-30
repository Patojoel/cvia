using System.Net;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-022 en E2E : un compte du Cameroun lit les packs de son pays par <c>GET /me/credit-packs</c>.</summary>
public sealed class MyCreditPacksTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string PacksUrl = "/api/v1/me/credit-packs";

    private readonly RecordingOtpSender _otp = new();
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        var connectionString = await postgres.CreateMigratedDatabase();
        _factory = new CvIaApiFactory(connectionString, configureServices: services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_otp);
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task S1_S2_R1_a_Cameroon_account_reads_the_three_packs_of_its_country_in_XAF()
    {
        var access = await SignUp();

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, PacksUrl);
        request.Headers.Add("Cookie", $"cvia_at={access}");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("XAF", body.RootElement.GetProperty("currency").GetString());
        var packs = body.RootElement.GetProperty("packs").EnumerateArray().ToList();
        Assert.Equal(["Discovery", "Standard", "Pro"], packs.Select(p => p.GetProperty("name").GetString()));
        Assert.Equal([1_000L, 2_500L, 5_000L], packs.Select(p => p.GetProperty("priceMinor").GetInt64()));
        Assert.Equal([false, true, false], packs.Select(p => p.GetProperty("isFeatured").GetBoolean()));
    }

    [Fact]
    public async Task The_packs_are_read_only_by_a_signed_in_user()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        using var response = await client.GetAsync(PacksUrl, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<string> SignUp()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Json("/api/v1/auth/otp/request",
            $$"""{"countryCode":"CM","nationalNumber":"612345678","channel":"whatsapp","uiLanguage":"en","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""");
        using var requested = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
        var device = requested.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_device=", StringComparison.Ordinal)).Split(';')[0];

        using var verify = Json("/api/v1/auth/otp/verify", $$"""{"phoneNumber":"+237612345678","code":"{{_otp.Sent[^1].Code}}"}""");
        verify.Headers.Add("Cookie", device);
        using var verified = await client.SendAsync(verify, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        var access = verified.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_at=", StringComparison.Ordinal)).Split(';')[0];
        return access["cvia_at=".Length..];
    }

    private static HttpRequestMessage Json(string url, string json)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };
        request.Headers.Add("X-CvIa-Request", "1");
        return request;
    }
}