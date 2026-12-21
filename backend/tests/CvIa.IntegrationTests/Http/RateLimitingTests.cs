using System.Net;
using System.Text.Json;

using CvIa.Api.Shared.Middleware;
using CvIa.Api.Shared.RateLimiting;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CvIa.IntegrationTests.Http;

public sealed class RateLimitingTests
{
    [Fact]
    public async Task The_otp_policy_refuses_the_call_after_the_hourly_limit_with_429_and_a_retry_delay()
    {
        await using var app = await StartApp(("RateLimiting:OtpRequestsPerIpPerHour", "2"));

        var first = await Get(app, "/otp");
        var second = await Get(app, "/otp");
        var third = await Get(app, "/otp");

        Assert.Equal(HttpStatusCode.OK, first.Status);
        Assert.Equal(HttpStatusCode.OK, second.Status);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.Status);
        Assert.Equal("TOO_MANY_REQUESTS", third.Code);
        Assert.True(third.RetryAfterSeconds is > 0 and <= 3600, $"Retry-After : {third.RetryAfterSeconds}");
    }

    [Fact]
    public async Task The_auth_policy_refuses_the_call_after_the_per_minute_limit()
    {
        await using var app = await StartApp(("RateLimiting:AuthRequestsPerIpPerMinute", "1"));

        var first = await Get(app, "/auth");
        var second = await Get(app, "/auth");

        Assert.Equal(HttpStatusCode.OK, first.Status);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.Status);
        Assert.True(second.RetryAfterSeconds is > 0 and <= 60, $"Retry-After : {second.RetryAfterSeconds}");
    }

    [Fact]
    public async Task The_two_policies_count_separately()
    {
        await using var app = await StartApp(("RateLimiting:OtpRequestsPerIpPerHour", "1"), ("RateLimiting:AuthRequestsPerIpPerMinute", "1"));

        await Get(app, "/otp");
        var auth = await Get(app, "/auth");

        Assert.Equal(HttpStatusCode.OK, auth.Status);
    }

    [Fact]
    public async Task A_route_without_a_policy_is_not_limited()
    {
        await using var app = await StartApp(("RateLimiting:OtpRequestsPerIpPerHour", "1"), ("RateLimiting:AuthRequestsPerIpPerMinute", "1"));

        for (var call = 0; call < 5; call++)
        {
            Assert.Equal(HttpStatusCode.OK, (await Get(app, "/free")).Status);
        }
    }

    private static async Task<WebApplication> StartApp(params (string Key, string Value)[] settings)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Production });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(settings.Select(s => new KeyValuePair<string, string?>(s.Key, s.Value)));
        builder.Services.AddErrorHandling();
        builder.Services.AddRateLimiting();

        var app = builder.Build();
        app.UseRateLimiter();
        app.MapGet("/otp", () => Results.Ok()).RequireRateLimiting(RateLimitPolicies.OtpPerIp);
        app.MapGet("/auth", () => Results.Ok()).RequireRateLimiting(RateLimitPolicies.AuthPerIp);
        app.MapGet("/free", () => Results.Ok());
        await app.StartAsync();
        return app;
    }

    private static async Task<Answer> Get(WebApplication app, string path)
    {
        using var response = await app.GetTestClient().GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        string? code = null;
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            using var json = JsonDocument.Parse(body);
            code = json.RootElement.GetProperty("code").GetString();
        }

        int? retryAfter = response.Headers.RetryAfter?.Delta is { } delta ? (int)delta.TotalSeconds : null;
        return new Answer(response.StatusCode, code, retryAfter);
    }

    private sealed record Answer(HttpStatusCode Status, string? Code, int? RetryAfterSeconds);
}