using System.Net;

using CvIa.Api.Shared.Middleware;
using CvIa.Api.Shared.Network;
using CvIa.Api.Shared.RateLimiting;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CvIa.IntegrationTests.Http;

/// <summary>I3 : quelle adresse le limiteur compte-t-il ? Le /64 pour IPv6, et l'en-tête X-Forwarded-For seulement d'un proxy connu.</summary>
public sealed class ClientAddressTests
{
    [Fact]
    public async Task Two_addresses_of_the_same_IPv6_64_prefix_share_one_counter()
    {
        await using var app = await StartApp(("RateLimiting:AuthRequestsPerIpPerMinute", "2"));

        var first = await Get(app, remote: "2001:db8:1:2::1");
        var second = await Get(app, remote: "2001:db8:1:2:ffff:ffff:ffff:ffff");
        var third = await Get(app, remote: "2001:db8:1:2:abcd::9");

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], [first, second, third]);
    }

    [Fact]
    public async Task Addresses_of_two_different_IPv6_64_prefixes_count_separately()
    {
        await using var app = await StartApp(("RateLimiting:AuthRequestsPerIpPerMinute", "1"));

        var first = await Get(app, remote: "2001:db8:1:2::1");
        var other = await Get(app, remote: "2001:db8:1:3::1");

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK], [first, other]);
    }

    [Fact]
    public async Task Two_different_IPv4_addresses_count_separately()
    {
        await using var app = await StartApp(("RateLimiting:AuthRequestsPerIpPerMinute", "1"));

        Assert.Equal(HttpStatusCode.OK, await Get(app, remote: "203.0.113.1"));
        Assert.Equal(HttpStatusCode.OK, await Get(app, remote: "203.0.113.2"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await Get(app, remote: "203.0.113.1"));
    }

    [Fact]
    public async Task An_X_Forwarded_For_from_a_known_proxy_is_followed()
    {
        await using var app = await StartApp(("RateLimiting:AuthRequestsPerIpPerMinute", "1"), ("ReverseProxy:KnownProxies:0", "10.0.0.1"));

        var visitorA = await Get(app, remote: "10.0.0.1", forwardedFor: "198.51.100.1");
        var visitorB = await Get(app, remote: "10.0.0.1", forwardedFor: "198.51.100.2");
        var visitorAgain = await Get(app, remote: "10.0.0.1", forwardedFor: "198.51.100.1");

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], [visitorA, visitorB, visitorAgain]);
    }

    [Fact]
    public async Task An_X_Forwarded_For_from_a_proxy_of_a_known_network_is_followed()
    {
        await using var app = await StartApp(("RateLimiting:AuthRequestsPerIpPerMinute", "1"), ("ReverseProxy:KnownNetworks:0", "10.1.0.0/16"));

        var visitorA = await Get(app, remote: "10.1.2.3", forwardedFor: "198.51.100.1");
        var visitorB = await Get(app, remote: "10.1.2.3", forwardedFor: "198.51.100.2");

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK], [visitorA, visitorB]);
    }

    [Fact]
    public async Task An_X_Forwarded_For_from_an_unknown_proxy_is_ignored_so_it_cannot_dodge_the_limit()
    {
        await using var app = await StartApp(("RateLimiting:AuthRequestsPerIpPerMinute", "1"), ("ReverseProxy:KnownProxies:0", "10.0.0.1"));

        var first = await Get(app, remote: "203.0.113.50", forwardedFor: "198.51.100.1");
        var forged = await Get(app, remote: "203.0.113.50", forwardedFor: "198.51.100.2");

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.TooManyRequests], [first, forged]);
    }

    [Fact]
    public async Task With_no_proxy_configured_the_header_is_ignored_even_from_a_loopback_address()
    {
        await using var app = await StartApp(("RateLimiting:AuthRequestsPerIpPerMinute", "1"));

        var first = await Get(app, remote: "127.0.0.1", forwardedFor: "198.51.100.1");
        var forged = await Get(app, remote: "127.0.0.1", forwardedFor: "198.51.100.2");

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.TooManyRequests], [first, forged]);
    }

    [Fact]
    public async Task An_invalid_known_proxy_stops_the_start()
    {
        await Assert.ThrowsAnyAsync<Exception>(() => StartApp(("ReverseProxy:KnownProxies:0", "pas-une-adresse")));
    }

    private static async Task<WebApplication> StartApp(params (string Key, string Value)[] settings)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Production });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(settings.Select(s => new KeyValuePair<string, string?>(s.Key, s.Value)));
        builder.Services.AddErrorHandling();
        builder.Services.AddRateLimiting();
        builder.Services.AddTrustedProxies();

        var app = builder.Build();
        // Ce que ferait la couche réseau : TestServer n'a pas d'adresse distante, le test la donne par un en-tête.
        app.Use((context, next) =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse(context.Request.Headers["X-Test-Remote"].ToString());
            return next();
        });
        app.UseTrustedProxies();
        app.UseRateLimiter();
        app.MapGet("/auth", () => Results.Ok()).RequireRateLimiting(RateLimitPolicies.AuthPerIp);
        await app.StartAsync();
        return app;
    }

    private static async Task<HttpStatusCode> Get(WebApplication app, string remote, string? forwardedFor = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/auth");
        request.Headers.Add("X-Test-Remote", remote);
        if (forwardedFor is not null)
        {
            request.Headers.Add("X-Forwarded-For", forwardedFor);
        }

        using var response = await app.GetTestClient().SendAsync(request, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }
}