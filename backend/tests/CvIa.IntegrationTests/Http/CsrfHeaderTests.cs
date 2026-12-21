using System.Net;
using System.Text.Json;

using CvIa.Api.Shared.Csrf;
using CvIa.Api.Shared.Middleware;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;

namespace CvIa.IntegrationTests.Http;

public sealed class CsrfHeaderTests
{
    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task A_write_under_the_api_without_the_header_is_refused_with_403(string method)
    {
        var (status, code) = await Send(method, "/api/v1/things", header: null);

        Assert.Equal(HttpStatusCode.Forbidden, status);
        Assert.Equal("CSRF_HEADER_MISSING", code);
    }

    [Fact]
    public async Task A_write_with_a_wrong_header_value_is_refused_with_403()
    {
        var (status, code) = await Send("POST", "/api/v1/things", header: "0");

        Assert.Equal(HttpStatusCode.Forbidden, status);
        Assert.Equal("CSRF_HEADER_MISSING", code);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task A_write_with_the_header_goes_through(string method)
    {
        var (status, _) = await Send(method, "/api/v1/things", header: "1");

        Assert.Equal(HttpStatusCode.NoContent, status);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    [InlineData("OPTIONS")]
    public async Task A_read_needs_no_header(string method)
    {
        var (status, _) = await Send(method, "/api/v1/things", header: null);

        Assert.NotEqual(HttpStatusCode.Forbidden, status);
    }

    [Fact]
    public async Task A_write_outside_the_api_needs_no_header()
    {
        var (status, _) = await Send("POST", "/health", header: null);

        Assert.Equal(HttpStatusCode.NoContent, status);
    }

    [Fact]
    public async Task A_path_that_only_starts_like_the_api_is_not_the_api()
    {
        var (status, _) = await Send("POST", "/apiary", header: null);

        Assert.Equal(HttpStatusCode.NoContent, status);
    }

    private static async Task<(HttpStatusCode Status, string? Code)> Send(string method, string path, string? header)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Production });
        builder.WebHost.UseTestServer();
        builder.Services.AddErrorHandling();

        await using var app = builder.Build();
        app.UseCsrfHeader();
        app.Map("/{**path}", () => Results.NoContent());
        await app.StartAsync();

        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (header is not null)
        {
            request.Headers.Add("X-CvIa-Request", header);
        }

        using var response = await app.GetTestClient().SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        string? code = null;
        if (body.Length > 0 && response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            using var json = JsonDocument.Parse(body);
            code = json.RootElement.GetProperty("code").GetString();
        }

        return (response.StatusCode, code);
    }
}