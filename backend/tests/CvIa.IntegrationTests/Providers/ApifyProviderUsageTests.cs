using System.Net;
using System.Text;

using CvIa.Application.JobSearches.Ports;
using CvIa.Infrastructure.JobSearches.Providers;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.IntegrationTests.Providers;

/// <summary>UC-121 R10 : ce qu'on demande à Apify sur son budget et ce qu'on lit de sa réponse, sans réseau.</summary>
public sealed class ApifyProviderUsageTests
{
    private const string Answer = """
        {"data":{"monthlyUsageCycle":{"startAt":"2026-12-24T00:00:00.000Z","endAt":"2027-01-23T23:59:59.999Z"},
                 "limits":{"maxMonthlyUsageUsd":5,"maxMonthlyActorComputeUnits":625},
                 "current":{"monthlyUsageUsd":0.6743247983053797,"monthlyActorComputeUnits":0}}}
        """;

    [Fact]
    public async Task The_limit_the_spending_and_the_renewal_are_read()
    {
        var server = new FakeServer(HttpStatusCode.OK, Answer);

        var usage = await Read(server);

        Assert.Equal(new ProviderUsage(5m, 0.6743247983053797m, new DateTimeOffset(2027, 1, 24, 0, 0, 0, TimeSpan.Zero)), usage);
        Assert.Equal(("GET", "https://api.apify.com/v2/users/me/limits", "Bearer jeton-de-test"), server.Sent);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, """{"error":{"message":"corps-secret"}}""")]
    [InlineData(HttpStatusCode.InternalServerError, "corps-secret")]
    [InlineData(HttpStatusCode.OK, "<html>corps-secret</html>")]
    [InlineData(HttpStatusCode.OK, """{"data":null}""")]
    [InlineData(HttpStatusCode.OK, """{"data":{"limits":{"maxMonthlyUsageUsd":5},"current":{"monthlyUsageUsd":1}}}""")]
    [InlineData(HttpStatusCode.OK, """{"data":{"monthlyUsageCycle":{"endAt":"2027-01-23T23:59:59.999Z"},"limits":{},"current":{"monthlyUsageUsd":1}}}""")]
    [InlineData(HttpStatusCode.OK, """{"data":{"monthlyUsageCycle":{"endAt":"2027-01-23T23:59:59.999Z"},"limits":{"maxMonthlyUsageUsd":5},"current":{"monthlyUsageUsd":-1}}}""")]
    public async Task An_unreadable_answer_gives_nothing_and_logs_neither_the_token_nor_the_body(HttpStatusCode status, string answer)
    {
        var logger = new RecordingLogger();

        Assert.Null(await Read(new FakeServer(status, answer), logger));

        var line = Assert.Single(logger.Lines);
        Assert.Equal(LogLevel.Warning, line.Level);
        Assert.DoesNotContain("jeton-de-test", line.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("corps-secret", line.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1e400")]
    [InlineData("\"NaN\"")]
    public async Task An_amount_that_is_not_a_number_we_can_hold_gives_nothing(string amount)
    {
        var answer = Answer.Replace("0.6743247983053797", amount, StringComparison.Ordinal);

        Assert.Null(await Read(new FakeServer(HttpStatusCode.OK, answer)));
    }

    [Fact]
    public async Task A_cycle_that_never_ends_gives_nothing()
    {
        var answer = Answer.Replace("2027-01-23T23:59:59.999Z", "9999-12-31T23:59:59.9999999Z", StringComparison.Ordinal);

        Assert.Null(await Read(new FakeServer(HttpStatusCode.OK, answer)));
    }

    private static Task<ProviderUsage?> Read(FakeServer server, RecordingLogger? logger = null) =>
        new ApifyProviderUsage(server, Options.Create(new ApifyOptions { Token = "jeton-de-test" }), logger ?? new RecordingLogger())
            .Read(TestContext.Current.CancellationToken);

    private sealed class RecordingLogger : ILogger<ApifyProviderUsage>
    {
        public List<(LogLevel Level, string Message)> Lines { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Lines.Add((logLevel, formatter(state, exception) + exception));
    }

    private sealed class FakeServer(HttpStatusCode status, string answer) : HttpMessageHandler, IHttpClientFactory
    {
        public (string Method, string Url, string Authorization) Sent { get; private set; }

        public HttpClient CreateClient(string name)
        {
            var client = new HttpClient(this, disposeHandler: false);
            ApifyClient.Configure(client);
            return client;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Sent = (request.Method.Method, request.RequestUri!.ToString(), request.Headers.Authorization!.ToString());
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(answer, Encoding.UTF8, "application/json") });
        }
    }
}