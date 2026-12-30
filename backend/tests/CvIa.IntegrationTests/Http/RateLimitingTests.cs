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
    public async Task UC111_R8_when_the_day_is_used_up_the_answer_says_to_wait_24_hours()
    {
        await using var app = await StartApp(("RateLimiting:OtpRequestsPerIpPerDay", "1"));
        await Get(app, "/otp");

        var refused = await Get(app, "/otp");

        Assert.Equal((HttpStatusCode.TooManyRequests, 86400, 86400), (refused.Status, refused.RetryAfterSeconds, refused.BodyRetryAfterSeconds));
    }

    [Fact]
    public async Task UC111_R8_a_call_refused_by_the_hour_does_not_count_in_the_day()
    {
        await using var app = await StartApp(("RateLimiting:OtpRequestsPerIpPerHour", "2"), ("RateLimiting:OtpRequestsPerIpPerDay", "3"));
        await Get(app, "/otp");
        await Get(app, "/otp");

        var refusals = new List<int?>();
        for (var call = 0; call < 3; call++)
        {
            refusals.Add((await Get(app, "/otp")).RetryAfterSeconds);
        }

        // Une journée épuisée répondrait 86 400 : elle garde donc son dernier passage.
        Assert.Equal([3600, 3600, 3600], refusals);
    }

    [Fact]
    public async Task Every_refusal_of_the_limiter_carries_its_delay_in_the_body_too()
    {
        await using var app = await StartApp(("RateLimiting:AuthRequestsPerIpPerMinute", "1"));
        await Get(app, "/auth");

        var refused = await Get(app, "/auth");

        Assert.Equal((60, 60), (refused.RetryAfterSeconds, refused.BodyRetryAfterSeconds));
    }

    [Fact]
    public void UC111_R8_an_address_gets_300_code_requests_a_day_by_default() =>
        Assert.Equal(300, new RateLimitingOptions().OtpRequestsPerIpPerDay);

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
    public async Task The_code_requests_and_the_session_routes_of_an_address_count_apart()
    {
        await using var app = await StartApp(("RateLimiting:OtpRequestsPerIpPerHour", "1"));
        await Get(app, "/otp");

        var session = await Get(app, "/session");

        Assert.Equal(HttpStatusCode.OK, session.Status);
    }

    [Fact]
    public async Task The_session_policy_counts_each_refresh_cookie_apart_and_refuses_the_same_cookie_after_its_limit()
    {
        await using var app = await StartApp(("RateLimiting:SessionRequestsPerTokenPerMinute", "2"));

        var first = await Get(app, "/session", Cookie("a"));
        var second = await Get(app, "/session", Cookie("a"));
        var third = await Get(app, "/session", Cookie("a"));
        var otherToken = await Get(app, "/session", Cookie("b"));

        Assert.Equal(HttpStatusCode.OK, first.Status);
        Assert.Equal(HttpStatusCode.OK, second.Status);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.Status);
        Assert.Equal(HttpStatusCode.OK, otherToken.Status);
    }

    [Fact]
    public async Task Calls_without_a_refresh_cookie_never_use_the_auth_budget_of_the_address()
    {
        await using var app = await StartApp(("RateLimiting:AuthRequestsPerIpPerMinute", "1"));

        for (var call = 0; call < 40; call++)
        {
            Assert.Equal(HttpStatusCode.OK, (await Get(app, "/session")).Status);
        }

        Assert.Equal(HttpStatusCode.OK, (await Get(app, "/auth")).Status);
    }

    [Fact]
    public async Task The_session_policy_has_a_wide_per_address_net_against_cookies_that_change_each_call()
    {
        await using var app = await StartApp(("RateLimiting:SessionRequestsPerIpPerMinute", "3"));

        var statuses = new List<HttpStatusCode>();
        for (var call = 0; call < 4; call++)
        {
            statuses.Add((await Get(app, "/session", Cookie("t" + call))).Status);
        }

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], statuses);
        Assert.Equal(HttpStatusCode.OK, (await Get(app, "/free")).Status);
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
        app.MapGet("/session", () => Results.Ok()).RequireRateLimiting(RateLimitPolicies.Session);
        app.MapGet("/free", () => Results.Ok());
        await app.StartAsync();
        return app;
    }

    private static string Cookie(string seed) => "cvia_rt=" + seed.PadRight(43, 'x');

    private static async Task<Answer> Get(WebApplication app, string path, string? cookie = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(path, UriKind.Relative));
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        using var response = await app.GetTestClient().SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        string? code = null;
        int? bodyRetryAfter = null;
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            using var json = JsonDocument.Parse(body);
            code = json.RootElement.GetProperty("code").GetString();
            bodyRetryAfter = json.RootElement.TryGetProperty("retryAfterSeconds", out var seconds) ? seconds.GetInt32() : null;
        }

        int? retryAfter = response.Headers.RetryAfter?.Delta is { } delta ? (int)delta.TotalSeconds : null;
        return new Answer(response.StatusCode, code, retryAfter, bodyRetryAfter);
    }

    private sealed record Answer(HttpStatusCode Status, string? Code, int? RetryAfterSeconds, int? BodyRetryAfterSeconds);
}