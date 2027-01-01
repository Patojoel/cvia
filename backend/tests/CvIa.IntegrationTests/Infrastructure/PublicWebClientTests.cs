using System.Net;
using System.Text;

using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;
using CvIa.Infrastructure.JobCatalog;
using CvIa.Infrastructure.Shared.PublicWeb;

using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>UC-119 R6 : ce que le service accepte d'un site, et comment il lit robots.txt. Aucun vrai site n'est joint.</summary>
public sealed class PublicWebClientTests : IDisposable
{
    private const string Contact = "lecture@cvia.test";

    private readonly FakeSite _site = new();
    private readonly FakeTimeProvider _clock = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _site.Dispose();

    private static Uri Url(string url = "https://a.exemple.test/offres") => new(url);

    [Fact]
    public async Task UC119_R6_robots_txt_is_asked_at_the_root_under_the_name_of_the_service()
    {
        _site.Answers = _ => Text("User-agent: *\nDisallow: /prive");

        var file = await Robots().Read(Url("https://a.exemple.test/fr/offres?page=1"), Ct);

        Assert.Equal((RobotsAnswer.Found, "User-agent: *\nDisallow: /prive", false), (file.Answer, file.Content, file.IsTruncated));
        var request = Assert.Single(_site.Requests);
        Assert.Equal("https://a.exemple.test/robots.txt", request.Url);
        Assert.Equal($"CvIaJobReader/1.0 (+{Contact})", request.UserAgent);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, RobotsAnswer.Missing)]
    [InlineData(HttpStatusCode.Gone, RobotsAnswer.Missing)]
    [InlineData(HttpStatusCode.Unauthorized, RobotsAnswer.Refused)]
    [InlineData(HttpStatusCode.Forbidden, RobotsAnswer.Refused)]
    [InlineData(HttpStatusCode.TooManyRequests, RobotsAnswer.Silent)]
    [InlineData(HttpStatusCode.InternalServerError, RobotsAnswer.Silent)]
    [InlineData(HttpStatusCode.ServiceUnavailable, RobotsAnswer.Silent)]
    [InlineData(HttpStatusCode.Accepted, RobotsAnswer.Silent)]
    [InlineData(HttpStatusCode.MethodNotAllowed, RobotsAnswer.Silent)]
    [InlineData(HttpStatusCode.NotAcceptable, RobotsAnswer.Silent)]
    [InlineData(HttpStatusCode.RequestTimeout, RobotsAnswer.Silent)]
    [InlineData(HttpStatusCode.UnavailableForLegalReasons, RobotsAnswer.Refused)]
    public async Task UC119_R6_the_status_of_the_site_says_what_it_answered(HttpStatusCode status, RobotsAnswer answer)
    {
        _site.Answers = _ => new HttpResponseMessage(status);

        Assert.Equal(answer, (await Robots().Read(Url(), Ct)).Answer);
    }

    [Theory]
    [InlineData("<!doctype html><title>Vérification</title>")]
    [InlineData("\uFEFF  \n<html></html>")]
    public async Task UC119_R6_a_web_page_in_place_of_robots_txt_says_nothing(string body)
    {
        _site.Answers = _ => Text(body);

        Assert.Equal(RobotsAnswer.Silent, (await Robots().Read(Url(), Ct)).Answer);
    }

    [Theory]
    [InlineData("//")]
    [InlineData("//[::")]
    [InlineData("//a..b/")]
    public async Task UC119_R6_a_malformed_redirection_counts_as_no_answer(string location)
    {
        _site.Answers = _ =>
        {
            var answer = new HttpResponseMessage(HttpStatusCode.Found);
            answer.Headers.TryAddWithoutValidation("Location", location);
            return answer;
        };

        Assert.Null(await Client().Get(Url(), 100, Ct));
    }

    [Fact]
    public async Task UC119_R6_a_redirection_from_https_to_http_is_refused()
    {
        _site.Answers = request => request.RequestUri!.Scheme == "https" ? Redirect("http://a.exemple.test/offres") : Text("ok");

        Assert.Null(await Client().Get(Url(), 100, Ct));
        Assert.Single(_site.Requests);
    }

    [Theory]
    [InlineData("3fff::1", false)]
    [InlineData("3fff:fff::1", false)]
    [InlineData("3ffe::1", true)]
    [InlineData("2001:20::1", false)]
    [InlineData("2001:2f::1", false)]
    [InlineData("2001:30::1", true)]
    public void UC119_R6_documentation_and_identifier_ranges_are_not_joined(string address, bool isPublic) =>
        Assert.Equal(isPublic, PublicAddresses.IsPublic(IPAddress.Parse(address)));

    [Fact]
    public async Task UC119_R6_no_more_than_500_kilobytes_of_robots_txt_are_read()
    {
        _site.Answers = _ => Text(new string('#', 600_000));

        var file = await Robots().Read(Url(), Ct);

        Assert.Equal((512_000, true), (file.Content.Length, file.IsTruncated));
    }

    [Theory]
    [InlineData("http://a.exemple.test/robots.txt", "https://www.a.exemple.test/robots.txt", 1)]
    [InlineData("https://www.a.exemple.test/robots.txt", "https://a.exemple.test/r", 1)]
    [InlineData("https://a.exemple.test/robots.txt", "https://emplois.a.exemple.test/r", 1)]
    [InlineData("https://a.exemple.test/robots.txt", "https://ailleurs.exemple.test/r", 0)]
    [InlineData("https://a.exemple.test/robots.txt", "https://xa.exemple.test/r", 0)]
    [InlineData("https://a.exemple.test/robots.txt", "ftp://a.exemple.test/r", 0)]
    public async Task UC119_R6_a_redirection_is_followed_on_the_same_site_only(string from, string to, int followed)
    {
        _site.Answers = request => request.RequestUri!.AbsoluteUri == from ? Redirect(to) : Text("ok");

        var response = await Client().Get(new Uri(from), 100, Ct);

        Assert.Equal(1 + followed, _site.Requests.Count);
        Assert.Equal(followed == 1 ? HttpStatusCode.OK : null, response?.Status);
    }

    [Fact]
    public async Task UC119_R6_the_fourth_redirection_is_not_followed_and_the_site_counts_as_silent()
    {
        var hops = 0;
        _site.Answers = _ => Redirect($"/r{++hops}");

        var file = await Robots().Read(Url(), Ct);

        Assert.Equal(RobotsAnswer.Silent, file.Answer);
        Assert.Equal(4, _site.Requests.Count);
    }

    [Fact]
    public async Task UC119_R6_a_site_that_says_nothing_for_15_seconds_counts_as_silent()
    {
        _site.Hangs = true;

        var reading = Robots().Read(Url(), Ct);
        _clock.Advance(TimeSpan.FromSeconds(14));
        Assert.False(reading.IsCompleted);
        _clock.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal(RobotsAnswer.Silent, (await reading).Answer);
    }

    [Fact]
    public async Task UC119_R6_a_broken_connection_counts_as_silent()
    {
        _site.Answers = _ => throw new HttpRequestException("coupé");

        Assert.Equal(RobotsAnswer.Silent, (await Robots().Read(Url(), Ct)).Answer);
    }

    [Fact]
    public async Task UC119_no_more_than_two_megabytes_are_ever_read()
    {
        _site.Answers = _ => Text(new string('a', 3 * 1024 * 1024));

        var response = await Client().Get(Url(), int.MaxValue, Ct);

        Assert.Equal((2 * 1024 * 1024, true), (response!.Body.Length, response.IsTruncated));
    }

    [Theory]
    [InlineData("http://127.0.0.1/offres")]
    [InlineData("http://169.254.169.254/offres")]
    [InlineData("http://localhost/offres")]
    [InlineData("http://8.8.8.8:6379/offres")]
    public async Task UC119_an_address_of_our_network_is_never_joined(string url)
    {
        var robots = Robots(new RealFactory());

        await Assert.ThrowsAsync<JobSourceLinkInvalid>(() => robots.Read(new Uri(url), Ct));
    }

    [Theory]
    [InlineData("", false)]
    [InlineData(Contact, true)]
    public void UC119_R6_without_a_contact_the_service_reads_nothing(string contact, bool isOn) =>
        Assert.Equal(isOn, new PublicRobotsFile(Client(), Options.Create(new JobCatalogOptions { Contact = contact })).IsOn);

    [Theory]
    [InlineData("", true)]
    [InlineData("lecture@cvia.test", true)]
    [InlineData("https://cvia.test/contact", true)]
    [InlineData("contactez-nous", false)]
    [InlineData("lecture@cvia.test)\r\nX-Test: 1", false)]
    [InlineData("Lecture <lecture@cvia.test>", false)]
    [InlineData("http://cvia.test/contact", false)]
    public void UC119_R6_the_contact_is_an_email_or_a_page_when_it_is_written(string contact, bool isValid) =>
        Assert.Equal(isValid, JobCatalogOptions.IsValidContact(contact));

    private PublicWebClient Client(IHttpClientFactory? factory = null) => new(factory ?? new FakeFactory(_site), _clock);

    private PublicRobotsFile Robots(IHttpClientFactory? factory = null) =>
        new(Client(factory), Options.Create(new JobCatalogOptions { Contact = Contact }));

    private static HttpResponseMessage Text(string text) =>
        new(HttpStatusCode.OK) { Content = new ByteArrayContent(Encoding.UTF8.GetBytes(text)) };

    private static HttpResponseMessage Redirect(string location) =>
        new(HttpStatusCode.MovedPermanently) { Headers = { Location = new Uri(location, UriKind.RelativeOrAbsolute) } };

    private sealed class FakeSite : HttpMessageHandler
    {
        public List<(string Url, string UserAgent)> Requests { get; } = [];

        public Func<HttpRequestMessage, HttpResponseMessage> Answers { get; set; } = _ => new HttpResponseMessage(HttpStatusCode.NotFound);

        public bool Hangs { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.RequestUri!.AbsoluteUri, request.Headers.UserAgent.ToString()));
            if (Hangs)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return Answers(request);
        }
    }

    private sealed class FakeFactory(FakeSite site) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name)
        {
            var client = new HttpClient(site, disposeHandler: false);
            PublicWebClient.Configure(client, Contact);
            return client;
        }
    }

    private sealed class RealFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name)
        {
            var client = new HttpClient(PublicWebHandler.Create());
            PublicWebClient.Configure(client, Contact);
            return client;
        }
    }
}