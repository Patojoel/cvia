using System.Net;
using System.Security.Cryptography;
using System.Text;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace CvIa.IntegrationTests.Providers;

/// <summary>L'adapter du vrai Google, sans réseau : un faux serveur de jetons et une JWKS de test.</summary>
public sealed class GoogleOAuthIdentityProviderTests : IDisposable
{
    private const string ClientId = "client-123.apps.googleusercontent.com";
    private const string RedirectUri = "https://app.example/api/v1/auth/google/callback";
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private readonly RSA _googleKey = RSA.Create(2048);
    private readonly FakeTimeProvider _time = new(Now);
    private readonly ScriptedTokenEndpoint _endpoint = new();
    private readonly ServiceProvider _services;

    public GoogleOAuthIdentityProviderTests()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:CvIa"] = "Host=localhost;Database=unused",
            ["Google:ClientId"] = ClientId,
            ["Google:ClientSecret"] = "secret-of-the-test",
            ["Google:RedirectUri"] = RedirectUri,
        }).Build();
        var jwks = new OpenIdConnectConfiguration();
        jwks.SigningKeys.Add(new RsaSecurityKey(_googleKey.ExportParameters(includePrivateParameters: false)) { KeyId = "test-key" });

        var services = new ServiceCollection().AddLogging().AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = "Production" })
            .AddSingleton<IConfiguration>(configuration).AddInfrastructure(configuration);
        services.AddHttpClient<CvIa.Infrastructure.Identity.Providers.GoogleOAuthIdentityProvider>()
            .ConfigurePrimaryHttpMessageHandler(() => _endpoint);
        services.RemoveAll<IConfigurationManager<OpenIdConnectConfiguration>>();
        services.AddSingleton<IConfigurationManager<OpenIdConnectConfiguration>>(new StaticConfigurationManager<OpenIdConnectConfiguration>(jwks));
        services.RemoveAll<TimeProvider>();
        services.AddSingleton<TimeProvider>(_time);
        _services = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _services.Dispose();
        _googleKey.Dispose();
    }

    [Fact]
    public void The_authorization_url_carries_the_client_the_registered_redirect_the_state_and_the_PKCE_challenge()
    {
        var url = Provider().AuthorizationUrl("the-state", "the-challenge");

        Assert.Equal("https://accounts.google.com/o/oauth2/v2/auth", url.GetLeftPart(UriPartial.Path));
        var query = System.Web.HttpUtility.ParseQueryString(url.Query);
        Assert.Equal(ClientId, query["client_id"]);
        Assert.Equal(RedirectUri, query["redirect_uri"]);
        Assert.Equal("code", query["response_type"]);
        Assert.Equal("openid email", query["scope"]);
        Assert.Equal("the-state", query["state"]);
        Assert.Equal("the-challenge", query["code_challenge"]);
        Assert.Equal("S256", query["code_challenge_method"]);
        Assert.Equal("select_account", query["prompt"]);
    }

    [Fact]
    public async Task A_valid_id_token_gives_the_identity_and_the_exchange_sends_the_code_the_verifier_and_the_redirect_once()
    {
        _endpoint.Reply(HttpStatusCode.OK, TokenBody(IdToken()));

        var identity = await Provider().ExchangeCode("the-code", "the-verifier", TestContext.Current.CancellationToken);

        Assert.Equal(new GoogleIdentity("google-sub-1", "awa@gmail.com", EmailIsVerified: true), identity);
        var request = Assert.Single(_endpoint.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://oauth2.googleapis.com/token", request.Uri);
        Assert.Contains("code=the-code", request.Body, StringComparison.Ordinal);
        Assert.Contains("code_verifier=the-verifier", request.Body, StringComparison.Ordinal);
        Assert.Contains("grant_type=authorization_code", request.Body, StringComparison.Ordinal);
        Assert.Contains("redirect_uri=" + Uri.EscapeDataString(RedirectUri), request.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_email_google_did_not_verify_is_reported_as_not_verified_the_domain_decides_to_refuse()
    {
        _endpoint.Reply(HttpStatusCode.OK, TokenBody(IdToken(emailVerified: false)));

        var identity = await Provider().ExchangeCode("c", "v", TestContext.Current.CancellationToken);

        Assert.False(identity.EmailIsVerified);
    }

    [Fact]
    public async Task A_token_for_another_client_is_refused()
    {
        _endpoint.Reply(HttpStatusCode.OK, TokenBody(IdToken(audience: "someone-else")));

        await Assert.ThrowsAsync<GoogleSignInUnavailable>(() => Provider().ExchangeCode("c", "v", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_token_from_another_issuer_is_refused()
    {
        _endpoint.Reply(HttpStatusCode.OK, TokenBody(IdToken(issuer: "https://evil.example")));

        await Assert.ThrowsAsync<GoogleSignInUnavailable>(() => Provider().ExchangeCode("c", "v", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_legacy_issuer_without_scheme_is_accepted()
    {
        _endpoint.Reply(HttpStatusCode.OK, TokenBody(IdToken(issuer: "accounts.google.com")));

        Assert.Equal("google-sub-1", (await Provider().ExchangeCode("c", "v", TestContext.Current.CancellationToken)).GoogleId);
    }

    [Fact]
    public async Task An_expired_token_is_refused_by_the_project_clock()
    {
        _endpoint.Reply(HttpStatusCode.OK, TokenBody(IdToken(expires: Now.AddMinutes(-2))));

        await Assert.ThrowsAsync<GoogleSignInUnavailable>(() => Provider().ExchangeCode("c", "v", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_token_signed_by_another_key_is_refused()
    {
        using var forger = RSA.Create(2048);
        _endpoint.Reply(HttpStatusCode.OK, TokenBody(IdToken(signWith: forger)));

        await Assert.ThrowsAsync<GoogleSignInUnavailable>(() => Provider().ExchangeCode("c", "v", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_unsigned_token_is_refused()
    {
        var unsigned = new JsonWebTokenHandler().CreateToken(
            $$"""{"iss":"https://accounts.google.com","aud":"{{ClientId}}","sub":"x","email":"a@b.c","exp":{{Now.AddHours(1).ToUnixTimeSeconds()}}}""");
        _endpoint.Reply(HttpStatusCode.OK, TokenBody(unsigned));

        await Assert.ThrowsAsync<GoogleSignInUnavailable>(() => Provider().ExchangeCode("c", "v", TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task A_refusal_from_google_is_unavailable_and_the_POST_is_not_retried(HttpStatusCode status)
    {
        _endpoint.Reply(status, """{"error":"invalid_grant"}""");

        await Assert.ThrowsAsync<GoogleSignInUnavailable>(() => Provider().ExchangeCode("c", "v", TestContext.Current.CancellationToken));

        Assert.Single(_endpoint.Requests);
    }

    [Fact]
    public async Task A_response_without_an_id_token_is_unavailable()
    {
        _endpoint.Reply(HttpStatusCode.OK, """{"access_token":"x"}""");

        await Assert.ThrowsAsync<GoogleSignInUnavailable>(() => Provider().ExchangeCode("c", "v", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_network_failure_is_unavailable()
    {
        _endpoint.Fail();

        await Assert.ThrowsAsync<GoogleSignInUnavailable>(() => Provider().ExchangeCode("c", "v", TestContext.Current.CancellationToken));
    }

    // --- Mise en place ---

    private IGoogleIdentityProvider Provider() => _services.CreateScope().ServiceProvider.GetRequiredService<IGoogleIdentityProvider>();

    private static string TokenBody(string idToken) => $$"""{"access_token":"a","id_token":"{{idToken}}","token_type":"Bearer"}""";

    private string IdToken(
        string issuer = "https://accounts.google.com",
        string audience = ClientId,
        bool emailVerified = true,
        DateTimeOffset? expires = null,
        RSA? signWith = null)
    {
        var key = new RsaSecurityKey(signWith ?? _googleKey) { KeyId = "test-key" };
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            IssuedAt = Now.UtcDateTime.AddMinutes(-1),
            NotBefore = Now.UtcDateTime.AddMinutes(-1),
            Expires = (expires ?? Now.AddHours(1)).UtcDateTime,
            Claims = new Dictionary<string, object> { ["sub"] = "google-sub-1", ["email"] = "awa@gmail.com", ["email_verified"] = emailVerified },
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256),
        });
    }

    private sealed class HostingEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "";
        public string ApplicationName { get; set; } = "tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed record Seen(HttpMethod Method, string Uri, string Body);

    private sealed class ScriptedTokenEndpoint : HttpMessageHandler
    {
        private HttpStatusCode _status = HttpStatusCode.OK;
        private string _body = "{}";
        private bool _fail;

        public List<Seen> Requests { get; } = [];

        public void Reply(HttpStatusCode status, string body) => (_status, _body) = (status, body);

        public void Fail() => _fail = true;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(new Seen(request.Method, request.RequestUri!.ToString(), request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken)));
            return _fail
                ? throw new HttpRequestException("réseau coupé")
                : new HttpResponseMessage(_status) { Content = new StringContent(_body, Encoding.UTF8, "application/json") };
        }
    }
}