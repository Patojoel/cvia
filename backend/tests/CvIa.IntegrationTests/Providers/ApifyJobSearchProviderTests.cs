using System.Net;
using System.Text;
using System.Text.Json;

using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Infrastructure.JobSearches.Providers;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CvIa.IntegrationTests.Providers;

/// <summary>UC-096 : ce qui part chez Apify et ce qu'on lit de sa réponse, sans réseau.</summary>
public sealed class ApifyJobSearchProviderTests
{
    private const string Answer = """
        [
          {
            "title": "Assistant comptable", "company": "Groupe Exemple", "location": "Douala", "metadata": ["il y a 3 jours"],
            "description": { "text": "Tenir la caisse.", "html": "<p>Tenir la caisse.</p>" },
            "dates": { "postedText": "il y a 3 jours", "postedAt": "2026-12-21T22:50:28.077Z", "validThrough": null },
            "source": { "name": "Emplois Exemple", "url": "https://exemple.test/1", "domain": "exemple.test" },
            "applyOptions": [{ "provider": "Autre", "url": "https://autre.test/1", "direct": null }, null],
            "applyUrl": "http://exemple.test/1"
          },
          null,
          {}
        ]
        """;

    [Fact]
    public async Task UC096_R12_only_the_job_the_town_the_country_and_the_language_leave()
    {
        var server = new FakeServer(HttpStatusCode.Created, Answer);

        await Provider(server).Find(
            new JobSearchQuery("Comptable", "Douala", "CM", "fr", Guid.CreateVersion7()), TestContext.Current.CancellationToken);

        Assert.Equal(
            "https://api.apify.com/v2/acts/kaix~google-jobs-scraper/run-sync-get-dataset-items?timeout=60&maxItems=10&maxTotalChargeUsd=0.02",
            server.Url);
        Assert.Equal("Bearer jeton-de-test", server.Authorization);
        using var body = JsonDocument.Parse(server.Body);
        Assert.Equal(
            """{"keyword":"Comptable","location":"Douala, Cameroon","maxItems":10,"fetchDetails":true,"locale":{"countryCode":"CM","languageCode":"fr"}}""",
            JsonSerializer.Serialize(body.RootElement));
    }

    [Fact]
    public async Task UC096_the_offers_are_read_and_a_strange_answer_breaks_nothing()
    {
        var found = await Provider(new FakeServer(HttpStatusCode.Created, Answer)).Find(Query, TestContext.Current.CancellationToken);

        Assert.Equal(2, found.Count);
        Assert.Equal(("Assistant comptable", "Groupe Exemple", "Tenir la caisse."), (found[0].Title, found[0].Company, found[0].Text));
        Assert.Equal(["http://exemple.test/1", "https://exemple.test/1", "https://autre.test/1"], found[0].Links);
        Assert.Equal((new DateOnly(2026, 12, 21), (DateOnly?)null), (found[0].PostedOn, found[0].ExpiresOn));
        Assert.Equal("", found[1].Title);
    }

    [Theory]
    [InlineData(HttpStatusCode.PaymentRequired, "[]")]
    [InlineData(HttpStatusCode.Unauthorized, "")]
    [InlineData(HttpStatusCode.Redirect, "")]
    [InlineData(HttpStatusCode.Created, "<html>")]
    [InlineData(HttpStatusCode.Created, """{"error":"run-failed"}""")]
    public async Task UC096_R3_any_failure_of_the_provider_is_a_closed_service(HttpStatusCode status, string answer) =>
        await Assert.ThrowsAsync<JobSearchUnavailable>(() => Provider(new FakeServer(status, answer)).Find(Query, TestContext.Current.CancellationToken));

    [Fact]
    public async Task UC096_R4_without_a_town_the_whole_country_is_searched()
    {
        var server = new FakeServer(HttpStatusCode.Created, "[]");

        Assert.Empty(await Provider(server).Find(Query with { Town = "" }, TestContext.Current.CancellationToken));

        Assert.Contains("\"location\":\"Cameroon\"", server.Body, StringComparison.Ordinal);
    }

    private static JobSearchQuery Query { get; } = new("Comptable", "Douala", "CM", "fr", TailoredCvId: null);

    private static ApifyJobSearchProvider Provider(FakeServer server) => new(
        server, Options.Create(new ApifyOptions { Token = "jeton-de-test" }), NullLogger<ApifyJobSearchProvider>.Instance);

    private sealed class FakeServer(HttpStatusCode status, string answer) : HttpMessageHandler, IHttpClientFactory
    {
        public string Url { get; private set; } = "";

        public string Authorization { get; private set; } = "";

        public string Body { get; private set; } = "";

        public HttpClient CreateClient(string name)
        {
            var client = new HttpClient(this, disposeHandler: false);
            ApifyJobSearchProvider.Configure(client);
            return client;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Url = request.RequestUri!.ToString();
            Authorization = request.Headers.Authorization!.ToString();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(answer, Encoding.UTF8, "application/json") };
        }
    }
}