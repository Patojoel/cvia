using System.Net;
using System.Text.Json;

using CvIa.Api.Shared.Middleware;
using CvIa.Domain.Shared.Errors;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;

namespace CvIa.IntegrationTests.Http;

public sealed class DomainExceptionHandlerTests
{
    [Fact]
    public async Task A_missing_resource_answers_404_with_its_code()
    {
        var response = await RequestThatThrows(new SampleNotFound());

        Assert.Equal(HttpStatusCode.NotFound, response.Status);
        Assert.Equal("SAMPLE_NOT_FOUND", response.Code);
    }

    [Fact]
    public async Task A_conflict_answers_409_with_its_code()
    {
        var response = await RequestThatThrows(new ConcurrencyConflictError());

        Assert.Equal(HttpStatusCode.Conflict, response.Status);
        Assert.Equal("CONCURRENCY_CONFLICT", response.Code);
    }

    [Fact]
    public async Task A_refused_business_rule_answers_422_with_its_code()
    {
        var response = await RequestThatThrows(new SampleRuleRefused());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.Status);
        Assert.Equal("SAMPLE_RULE_REFUSED", response.Code);
    }

    [Fact]
    public async Task An_unauthenticated_error_answers_401_with_its_code()
    {
        var response = await RequestThatThrows(new SampleUnauthenticated());

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal("SAMPLE_UNAUTHENTICATED", response.Code);
    }

    [Fact]
    public async Task A_service_that_does_not_answer_gives_503_with_its_code()
    {
        var response = await RequestThatThrows(new SampleServiceDown());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.Status);
        Assert.Equal("SAMPLE_SERVICE_DOWN", response.Code);
    }

    [Fact]
    public async Task The_numeric_details_of_an_error_reach_the_client_as_extensions()
    {
        var response = await RequestThatThrows(new SampleRuleWithDetails());

        Assert.Equal(422, (int)response.Status);
        Assert.Equal(2, response.Extension("remainingAttempts"));
        Assert.Equal(900, response.Extension("retryAfterSeconds"));
    }

    [Fact]
    public async Task Answers_in_problem_details_format()
    {
        var response = await RequestThatThrows(new SampleRuleRefused());

        Assert.Equal("application/problem+json", response.ContentType);
    }

    [Fact]
    public async Task An_unexpected_error_answers_500_without_revealing_its_details()
    {
        var response = await RequestThatThrows(new InvalidOperationException("mot de passe de la base : secret"));

        Assert.Equal(HttpStatusCode.InternalServerError, response.Status);
        Assert.Null(response.Code);
        Assert.DoesNotContain("secret", response.Body, StringComparison.Ordinal);
    }

    private static async Task<ErrorResponse> RequestThatThrows(Exception exception)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Production });
        builder.WebHost.UseTestServer();
        builder.Services.AddErrorHandling();

        await using var app = builder.Build();
        app.UseExceptionHandler();
        app.MapGet("/", () => { throw exception; });
        await app.StartAsync();

        using var response = await app.GetTestClient().GetAsync(new Uri("/", UriKind.Relative));
        var body = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(body);
        var code = json.RootElement.TryGetProperty("code", out var value) ? value.GetString() : null;
        var numbers = json.RootElement.EnumerateObject()
            .Where(property => property.Value.ValueKind == JsonValueKind.Number)
            .ToDictionary(property => property.Name, property => property.Value.GetInt32());

        return new ErrorResponse(response.StatusCode, response.Content.Headers.ContentType?.MediaType, code, body, numbers);
    }

    private sealed record ErrorResponse(
        HttpStatusCode Status, string? ContentType, string? Code, string Body, Dictionary<string, int> Numbers)
    {
        public int? Extension(string name) => Numbers.TryGetValue(name, out var value) ? value : null;
    }

    private sealed class SampleUnauthenticated() : UnauthenticatedError("SAMPLE_UNAUTHENTICATED", "Connexion requise.");

    private sealed class SampleServiceDown() : ServiceUnavailableError("SAMPLE_SERVICE_DOWN", "Le service ne répond pas.");

    private sealed class SampleRuleWithDetails() : BusinessRuleViolation("SAMPLE_RULE_WITH_DETAILS", "Refusé.")
    {
        public override IReadOnlyDictionary<string, object> Details { get; } =
            new Dictionary<string, object> { ["remainingAttempts"] = 2, ["retryAfterSeconds"] = 900 };
    }

    private sealed class SampleNotFound() : NotFoundError("SAMPLE_NOT_FOUND", "L'exemple est introuvable.");

    private sealed class SampleRuleRefused() : BusinessRuleViolation("SAMPLE_RULE_REFUSED", "La règle d'exemple refuse l'action.");
}