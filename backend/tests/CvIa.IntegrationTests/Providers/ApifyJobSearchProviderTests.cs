using System.Collections.Concurrent;
using System.Net;
using System.Text;

using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Infrastructure.JobSearches.Providers;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Providers;

/// <summary>UC-096, UC-112 : ce qui part chez Apify et ce qu'on lit de ses réponses, sans réseau.</summary>
public sealed class ApifyJobSearchProviderTests
{
    private const string Google = "kaix~google-jobs-scraper";
    private const string LinkedIn = "valig~linkedin-jobs-scraper";
    private const string JobsPipe = "jobspipe~jobspipe-job-search";

    private const string GoogleAnswer = """
        [
          {
            "title": "Assistant comptable", "company": "Groupe Exemple", "location": "Douala", "metadata": ["il y a 3 jours"],
            "description": { "text": "Tenir la caisse.", "html": "<p>Tenir la caisse.</p>" },
            "dates": { "postedText": "il y a 3 jours", "postedAt": "2026-12-21T22:50:28.077Z", "validThrough": null },
            "source": { "name": "Emplois Exemple", "url": "https://exemple.test/1", "domain": "exemple.test" },
            "applyOptions": [{ "provider": "Autre", "url": "https://autre.test/1", "direct": null }, null],
            "applyUrl": "http://exemple.test/1", "workArrangement": { "type": "remote", "label": null }
          },
          null,
          {}
        ]
        """;

    private const string LinkedInAnswer = """
        [{
          "title": "Comptable senior", "companyName": "Cabinet Exemple", "location": "Yaoundé, Centre, Cameroon", "postedDate": "2026-12-12T00:00:00.000Z",
          "url": "https://cm.linkedin.com/jobs/view/comptable-1", "applyUrl": "", "description": "Tenir les comptes."
        }]
        """;

    private const string JobsPipeAnswer = """
        [{
          "job_title": "Accountant", "company": "Exemple Ltd", "location": "Lagos, Nigeria", "date_posted": "2026-12-28T06:58:33+00:00",
          "expires_at": "2027-01-27 12:59:59", "url": "https://emplois.test/9", "source_url": "https://emplois.test/9", "final_url": null,
          "remote": true, "description": "Keep the books."
        }]
        """;

    [Fact]
    public async Task UC112_R11_only_the_search_leaves_to_the_three_sources()
    {
        var server = new FakeServer();

        await Provider(server).Find(
            new JobSearchQuery("Comptable", "Douala", "CM", "fr", Guid.CreateVersion7()), TestContext.Current.CancellationToken);

        Assert.Equal(3, server.Sent.Count);
        Assert.All(server.Sent.Values, sent => Assert.Equal("Bearer jeton-de-test", sent.Authorization));
        Assert.EndsWith($"/acts/{Google}/run-sync-get-dataset-items?timeout=60&maxItems=10&maxTotalChargeUsd=0.05", server.Sent[Google].Url, StringComparison.Ordinal);
        Assert.Equal(
            """{"keyword":"Comptable","location":"Douala, Cameroon","maxItems":10,"includeJobDetails":true,"locale":{"countryCode":"CM","languageCode":"fr"}}""",
            server.Sent[Google].Body);
        Assert.Equal("""{"keywords":"Comptable","location":"Douala, Cameroon","datePosted":"r2592000","limit":10}""", server.Sent[LinkedIn].Body);
        Assert.Equal(
            """{"searchTerms":["Comptable"],"countries":["CM"],"locations":["Douala"],"postedAfter":"2026-11-28","maxItems":10}""",
            server.Sent[JobsPipe].Body);
    }

    [Fact]
    public async Task UC112_R6_the_period_and_the_number_of_offers_go_to_each_source()
    {
        var server = new FakeServer();

        await Provider(server).Find(
            Query with { Offers = 20, Town = "", From = new DateOnly(2026, 12, 22), To = new DateOnly(2026, 12, 24) }, TestContext.Current.CancellationToken);

        Assert.All(server.Sent.Values, sent => Assert.Contains("&maxItems=20&", sent.Url, StringComparison.Ordinal));
        Assert.Contains("""{"datePosted":"week"}""", server.Sent[Google].Body, StringComparison.Ordinal);
        Assert.Contains("\"location\":\"Cameroon\"", server.Sent[Google].Body, StringComparison.Ordinal);
        Assert.Contains("\"datePosted\":\"r604800\"", server.Sent[LinkedIn].Body, StringComparison.Ordinal);
        Assert.Equal(
            """{"searchTerms":["Comptable"],"countries":["CM"],"postedAfter":"2026-12-22","postedBefore":"2026-12-25","maxItems":20}""",
            server.Sent[JobsPipe].Body);
    }

    [Fact]
    public async Task UC112_R5_a_remote_search_only_asks_the_source_that_can_sort_it()
    {
        var server = new FakeServer { [JobsPipe] = JobsPipeAnswer };

        var found = await Provider(server).Find(Query with { Town = "", CountryCode = "", IsRemote = true }, TestContext.Current.CancellationToken);

        Assert.Equal("""{"searchTerms":["Comptable"],"postedAfter":"2026-11-28","remote":true,"maxItems":10}""", Assert.Single(server.Sent).Value.Body);
        Assert.True(Assert.Single(found).IsRemote);
    }

    [Fact]
    public async Task UC112_each_source_gives_an_offer_in_turn()
    {
        var server = new FakeServer { [Google] = GoogleAnswer, [LinkedIn] = LinkedInAnswer, [JobsPipe] = JobsPipeAnswer };

        var found = await Provider(server).Find(Query, TestContext.Current.CancellationToken);

        Assert.Equal(["Assistant comptable", "Comptable senior", "Accountant", ""], found.Select(posting => posting.Title));
        Assert.Equal(["Groupe Exemple", "Cabinet Exemple", "Exemple Ltd", ""], found.Select(posting => posting.Company));
        Assert.Equal(["Tenir la caisse.", "Tenir les comptes.", "Keep the books.", ""], found.Select(posting => posting.Text));
        Assert.Equal(["http://exemple.test/1", "https://exemple.test/1", "https://autre.test/1"], found[0].Links);
        Assert.Equal("https://cm.linkedin.com/jobs/view/comptable-1", found[1].Links[0]);
        Assert.Equal([new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 28), null], found.Select(posting => posting.PostedOn));
        Assert.Equal([null, null, new DateOnly(2027, 1, 27), null], found.Select(posting => posting.ExpiresOn));
        Assert.Equal([true, false, true, false], found.Select(posting => posting.IsRemote));
    }

    [Theory]
    [InlineData(HttpStatusCode.PaymentRequired, "[]")]
    [InlineData(HttpStatusCode.Unauthorized, "")]
    [InlineData(HttpStatusCode.Redirect, "")]
    [InlineData(HttpStatusCode.Created, "<html>")]
    [InlineData(HttpStatusCode.Created, """{"error":"run-failed"}""")]
    public async Task UC112_R8_a_source_that_fails_stops_nothing_and_all_of_them_close_the_service(HttpStatusCode status, string answer)
    {
        var one = new FakeServer { [LinkedIn] = LinkedInAnswer, Failing = [Google, JobsPipe], Status = status, Failure = answer };
        Assert.Equal("Comptable senior", Assert.Single(await Provider(one).Find(Query, TestContext.Current.CancellationToken)).Title);

        var none = new FakeServer { Failing = [Google, LinkedIn, JobsPipe], Status = status, Failure = answer };
        await Assert.ThrowsAsync<JobSearchUnavailable>(() => Provider(none).Find(Query, TestContext.Current.CancellationToken));
    }

    /// <summary>UC-121 R10 : chaque outil est borné à 0,05 $, quel que soit le nombre d'offres : une recherche coûte au pire 0,15 $.</summary>
    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    public async Task UC121_R10_the_worst_cost_of_a_search_does_not_grow_with_the_offers(int offers)
    {
        var server = new FakeServer();

        await Provider(server).Find(Query with { Offers = offers }, TestContext.Current.CancellationToken);

        Assert.Equal(3, server.Sent.Count);
        Assert.All(server.Sent.Values, sent => Assert.EndsWith("&maxTotalChargeUsd=0.05", sent.Url, StringComparison.Ordinal));
        Assert.Equal(new ProviderAllowance(5_000_000, 150_000), ApifyJobSearchProvider.AllowanceOf(new ApifyOptions()));
    }

    [Fact]
    public async Task UC112_no_more_tools_at_once_than_the_plan_accepts()
    {
        var server = new FakeServer { IsSlow = true };
        var provider = Provider(server, maxParallelRuns: 2);

        await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => provider.Find(Query, TestContext.Current.CancellationToken)));

        Assert.Equal(2, server.MostAtOnce);
    }

    /// <summary>Chaque pays permis a un nom à donner aux sites d'emploi.</summary>
    [Fact]
    public void UC112_R3_every_country_has_a_name()
    {
        var codes = (from first in Enumerable.Range('A', 26) from second in Enumerable.Range('A', 26) select $"{(char)first}{(char)second}")
            .Where(Countries.Exists).ToList();

        Assert.Equal(243, codes.Count);
        Assert.All(codes, code => Assert.True(Places.CountryOf(code).Length > 3, code));
        Assert.Equal(codes.Count, codes.Select(Places.CountryOf).Distinct().Count());
    }

    private static JobSearchQuery Query { get; } = new("Comptable", "Douala", "CM", "fr", TailoredCvId: null);

    private static ApifyJobSearchProvider Provider(FakeServer server, int maxParallelRuns = 4)
    {
        var options = Options.Create(new ApifyOptions { Token = "jeton-de-test", MaxParallelRuns = maxParallelRuns });
        return new ApifyJobSearchProvider(
            new ApifyClient(server, options, NullLogger<ApifyClient>.Instance), options, new FakeTimeProvider(new DateTimeOffset(2026, 12, 28, 9, 0, 0, TimeSpan.Zero)));
    }

    /// <summary>Apify : une réponse par outil, vide par défaut.</summary>
    private sealed class FakeServer : HttpMessageHandler, IHttpClientFactory
    {
        private readonly Dictionary<string, string> _answers = [];
        private int _running;

        public string this[string actor]
        {
            set => _answers[actor] = value;
        }

        public IReadOnlyList<string> Failing { get; init; } = [];

        public HttpStatusCode Status { get; init; }

        public string Failure { get; init; } = "";

        public bool IsSlow { get; init; }

        public int MostAtOnce { get; private set; }

        public ConcurrentDictionary<string, (string Url, string Authorization, string Body)> Sent { get; } = new();

        public HttpClient CreateClient(string name)
        {
            var client = new HttpClient(this, disposeHandler: false);
            ApifyClient.Configure(client);
            return client;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var running = Interlocked.Increment(ref _running);
            lock (_answers)
            {
                MostAtOnce = Math.Max(MostAtOnce, running);
            }

            var actor = Uri.UnescapeDataString(request.RequestUri!.Segments[3].TrimEnd('/'));
            Sent[actor] = (request.RequestUri.ToString(), request.Headers.Authorization!.ToString(), await request.Content!.ReadAsStringAsync(cancellationToken));
            if (IsSlow)
            {
                await Task.Delay(30, cancellationToken);
            }

            Interlocked.Decrement(ref _running);
            return Failing.Contains(actor) ? Answer(Status, Failure) : Answer(HttpStatusCode.Created, _answers.GetValueOrDefault(actor, "[]"));
        }

        private static HttpResponseMessage Answer(HttpStatusCode status, string body) =>
            new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}