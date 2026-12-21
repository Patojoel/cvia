using System.Net;
using System.Net.Http.Headers;

using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CvIa.IntegrationTests.Http;

public sealed class ApiSecurityTests(PostgresFixture postgres) : IAsyncLifetime
{
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync() =>
        _factory = new CvIaApiFactory(await postgres.CreateMigratedDatabase());

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task The_health_check_answers_200_without_a_token()
    {
        using var response = await Get("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_route_under_the_api_answers_401_without_a_token()
    {
        using var response = await Get("/api/v1/unknown");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_valid_token_gets_past_authentication()
    {
        using var response = await Get("/api/v1/unknown", CvIaApiFactory.CreateToken(Guid.CreateVersion7()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task An_expired_token_answers_401()
    {
        var token = CvIaApiFactory.CreateToken(Guid.CreateVersion7(), lifetime: TimeSpan.FromMinutes(-10));

        using var response = await Get("/api/v1/unknown", token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_token_signed_with_another_key_answers_401()
    {
        var token = CvIaApiFactory.CreateToken(Guid.CreateVersion7(), signingKey: CvIaApiFactory.OtherSigningKey);

        using var response = await Get("/api/v1/unknown", token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_valid_token_that_is_not_an_access_token_answers_401()
    {
        var token = CvIaApiFactory.CreateToken(Guid.CreateVersion7(), tokenType: "JWT");

        using var response = await Get("/api/v1/unknown", token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task The_access_token_is_read_from_the_cvia_at_cookie_when_there_is_no_header()
    {
        var cookie = $"cvia_at={CvIaApiFactory.CreateToken(Guid.CreateVersion7())}";

        using var response = await Get("/api/v1/unknown", cookie: cookie);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_bad_cookie_token_answers_401()
    {
        using var response = await Get("/api/v1/unknown", cookie: "cvia_at=not-a-jwt");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task The_authorization_header_wins_over_the_cookie()
    {
        var goodCookie = $"cvia_at={CvIaApiFactory.CreateToken(Guid.CreateVersion7())}";
        var expiredHeader = CvIaApiFactory.CreateToken(Guid.CreateVersion7(), lifetime: TimeSpan.FromMinutes(-10));

        using var response = await Get("/api/v1/unknown", expiredHeader, cookie: goodCookie);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task OpenAPI_is_only_served_in_development()
    {
        using var response = await Get("/openapi/v1.json", CvIaApiFactory.CreateToken(Guid.CreateVersion7()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Answers_are_never_cached_and_cannot_load_anything()
    {
        using var response = await Get("/health");

        Assert.Equal("no-store", Header(response, "Cache-Control"));
        Assert.Equal("default-src 'none'; frame-ancestors 'none'", Header(response, "Content-Security-Policy"));
    }

    [Fact]
    public void Kestrel_hides_its_name_and_limits_the_body_to_1_MiB()
    {
        var kestrel = _factory.Services.GetRequiredService<IOptions<KestrelServerOptions>>().Value;

        Assert.False(kestrel.AddServerHeader);
        Assert.Equal(1_048_576, kestrel.Limits.MaxRequestBodySize);
    }

    [Fact]
    public async Task Every_answer_carries_the_security_headers()
    {
        using var response = await Get("/health");

        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal("no-referrer", Header(response, "Referrer-Policy"));
        Assert.Equal("DENY", Header(response, "X-Frame-Options"));
    }

    [Fact]
    public async Task An_allowed_origin_receives_the_CORS_header()
    {
        using var response = await Get("/health", origin: CvIaApiFactory.AllowedOrigin);

        Assert.Equal(CvIaApiFactory.AllowedOrigin, Header(response, "Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task An_unknown_origin_receives_no_CORS_header()
    {
        using var response = await Get("/health", origin: "https://evil.example");

        Assert.Null(Header(response, "Access-Control-Allow-Origin"));
    }

    [Fact]
    public void JSON_is_strict()
    {
        var options = _factory.Services.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;

        Assert.Equal(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow, options.UnmappedMemberHandling);
        Assert.Equal(System.Text.Json.Serialization.JsonNumberHandling.Strict, options.NumberHandling);
        Assert.False(options.PropertyNameCaseInsensitive);
        Assert.False(options.AllowDuplicateProperties);
        Assert.Contains(options.Converters, c => c is System.Text.Json.Serialization.JsonStringEnumConverter);
    }

    private async Task<HttpResponseMessage> Get(string path, string? token = null, string? origin = null, string? cookie = null)
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? values.Single() : null;
}