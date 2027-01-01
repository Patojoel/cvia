using System.Net;

using CvIa.Domain.JobOffers.Errors;
using CvIa.Infrastructure.JobOffers.Reading;
using CvIa.Infrastructure.Shared.PublicWeb;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>UC-052, SSRF : le lecteur de pages ne joint jamais une adresse privée, locale ou réservée, et ne garde que le texte lisible.</summary>
public sealed class JobOfferPageFetcherTests
{
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.1.2.3")]
    [InlineData("172.16.0.1")]
    [InlineData("192.168.1.10")]
    [InlineData("169.254.169.254")]
    [InlineData("100.64.0.1")]
    [InlineData("0.0.0.0")]
    [InlineData("224.0.0.1")]
    [InlineData("255.255.255.255")]
    [InlineData("::1")]
    [InlineData("::")]
    [InlineData("fe80::1")]
    [InlineData("fd00::1")]
    [InlineData("ff02::1")]
    [InlineData("::ffff:127.0.0.1")]
    [InlineData("::ffff:169.254.169.254")]
    [InlineData("64:ff9b::a9fe:a9fe")]
    [InlineData("2001:db8::1")]
    public void Refuses_a_private_local_or_reserved_address(string address) =>
        Assert.False(PublicAddresses.IsPublic(IPAddress.Parse(address)));

    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("41.202.219.1")]
    [InlineData("2a00:1450:4007:80e::200e")]
    public void Accepts_a_public_address(string address) =>
        Assert.True(PublicAddresses.IsPublic(IPAddress.Parse(address)));

    [Theory]
    [InlineData("http://127.0.0.1/")]
    [InlineData("http://169.254.169.254/latest/meta-data/")]
    [InlineData("http://[::1]:8080/")]
    [InlineData("http://localhost:5180/")]
    [InlineData("http://0x7f000001/")]
    [InlineData("http://8.8.8.8:6379/")]
    public async Task Never_connects_to_a_local_address(string url)
    {
        var fetcher = new HttpJobOfferPageFetcher(new OneClientFactory());

        await Assert.ThrowsAsync<JobOfferLinkInvalid>(() => fetcher.Fetch(url, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("//")]
    [InlineData("//[::")]
    [InlineData("//a..b/")]
    public async Task A_malformed_redirection_makes_an_unreadable_link(string location)
    {
        var fetcher = new HttpJobOfferPageFetcher(new RedirectingFactory(location));

        await Assert.ThrowsAsync<JobOfferLinkUnreadable>(() => fetcher.Fetch("https://a.exemple.test/offre", TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Keeps_the_visible_text_of_a_page_only()
    {
        const string html = """
            <html><head><title>x</title><script>var token = "secret";</script></head>
            <body><style>.a{}</style><h1>Comptable</h1><p>Entreprise&nbsp;: Sotrac &amp; fils</p><noscript>active js</noscript></body></html>
            """;

        Assert.Equal("Comptable\nEntreprise : Sotrac & fils", PageText.FromHtml(html));
    }

    private sealed class RedirectingFactory(string location) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new Redirecting(location));
    }

    private sealed class Redirecting(string location) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(HttpStatusCode.Found);
            response.Headers.TryAddWithoutValidation("Location", location);
            return Task.FromResult(response);
        }
    }

    private sealed class OneClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name)
        {
            var client = new HttpClient(HttpJobOfferPageFetcher.CreateHandler());
            HttpJobOfferPageFetcher.Configure(client);
            return client;
        }
    }
}