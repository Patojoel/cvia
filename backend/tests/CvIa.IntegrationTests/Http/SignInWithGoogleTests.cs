using System.Net;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-004 en E2E : départ, retour de Google, cookies de session, redirections vers le front.</summary>
public sealed class SignInWithGoogleTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string StartQuery = "country=CM&language=fr&termsVersion=2026-12-20&referralCode=AWA123";
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Start);
    private readonly ConfigurableGoogleIdentityProvider _google = new();
    private string _connectionString = null!;
    private CvIaApiFactory _real = null!;
    private CvIaApiFactory _configurable = null!;

    public async ValueTask InitializeAsync()
    {
        _connectionString = await postgres.CreateMigratedDatabase();
        _real = new CvIaApiFactory(_connectionString, configureServices: services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_time);
        });
        _configurable = new CvIaApiFactory(_connectionString, configureServices: services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_time);
            services.RemoveAll<IGoogleIdentityProvider>();
            services.AddSingleton<IGoogleIdentityProvider>(_google);
        });
    }

    public async ValueTask DisposeAsync()
    {
        await _real.DisposeAsync();
        await _configurable.DisposeAsync();
    }

    // --- Le fake de développement, parcours complet ---

    [Fact]
    public async Task S5_with_the_dev_fake_start_then_callback_lands_on_app_with_the_session_cookies_and_GET_me_shows_the_demo_account()
    {
        var landing = await SignInThroughFake();

        Assert.Equal(HttpStatusCode.Found, landing.Status);
        Assert.Equal("http://localhost:5173/app", landing.Location);
        var access = Assert.Single(landing.SetCookies, c => c.StartsWith("cvia_at=", StringComparison.Ordinal));
        var refresh = Assert.Single(landing.SetCookies, c => c.StartsWith("cvia_rt=", StringComparison.Ordinal));
        Assert.All(new[] { access, refresh }, c =>
        {
            Assert.Contains("httponly", c, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("samesite=strict", c, StringComparison.OrdinalIgnoreCase);
        });

        var me = await Get("/api/v1/me", string.Join("; ", new[] { access, refresh }.Select(c => c.Split(';')[0])), _real);
        Assert.Equal(HttpStatusCode.OK, me.Status);
        using var profile = JsonDocument.Parse(me.Body);
        Assert.Equal("demo.google@cvia.local", profile.RootElement.GetProperty("email").GetString());
        Assert.Equal(JsonValueKind.Null, profile.RootElement.GetProperty("phoneNumber").ValueKind);
        Assert.True(profile.RootElement.GetProperty("hasGoogleSignIn").GetBoolean());
        Assert.Equal("CM", profile.RootElement.GetProperty("countryCode").GetString());
    }

    [Fact]
    public async Task The_start_redirects_to_the_callback_with_the_fake_code_and_sets_the_encrypted_Lax_state_cookie()
    {
        var start = await Get($"/api/v1/auth/google/start?{StartQuery}", cookie: null, _real);

        Assert.Equal(HttpStatusCode.Found, start.Status);
        var location = new Uri(start.Location!);
        Assert.Equal("http://localhost:5173/api/v1/auth/google/callback", location.GetLeftPart(UriPartial.Path));
        var query = System.Web.HttpUtility.ParseQueryString(location.Query);
        Assert.Equal("fake", query["code"]);
        Assert.True(query["state"]!.Length >= 43);
        var cookie = Assert.Single(start.SetCookies, c => c.StartsWith("cvia_google=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/v1/auth/google", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("max-age=600", cookie, StringComparison.OrdinalIgnoreCase);
        var value = CookieValue(cookie);
        Assert.DoesNotContain(query["state"]!, value, StringComparison.Ordinal);
        Assert.DoesNotContain("AWA123", value, StringComparison.Ordinal);
    }

    [Fact]
    public async Task S4_the_new_account_keeps_the_country_the_language_the_terms_and_the_referral_code_and_emits_only_UserRegistered()
    {
        await SignInThroughFake(query: "country=CM&language=en&termsVersion=2026-12-20&referralCode=AWA123");

        Assert.Equal(("CM", "en"), (await Scalar<string>("SELECT country_code FROM users"), await Scalar<string>("SELECT ui_language FROM users")));
        Assert.Equal(DBNull.Value, await Scalar<object>("SELECT phone_number FROM users"));
        Assert.Equal("demo.google@cvia.local", await Scalar<string>("SELECT email FROM user_emails"));
        Assert.Equal(Start, await ScalarTime("SELECT verified_at FROM user_emails"));
        Assert.Equal("fake-google-demo", await Scalar<string>("SELECT google_id FROM user_google_identities"));
        Assert.Equal(CvIaApiFactory.TermsVersion, await Scalar<string>("SELECT terms_version FROM user_registrations"));
        Assert.Equal("AWA123", await Scalar<string>("SELECT referral_code FROM user_registrations"));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM sessions"));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM outbox_messages"));
        var payload = await Scalar<string>("SELECT payload::text FROM outbox_messages");
        Assert.Contains("\"SignUpMethod\":\"google\"", payload.Replace(" ", ""), StringComparison.Ordinal);
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM outbox_messages WHERE type = 'identity.phone_number_verified'"));
        Assert.DoesNotContain("demo.google", payload, StringComparison.Ordinal);
    }

    [Fact]
    public async Task S5_a_second_sign_in_reuses_the_account_opens_a_new_session_and_emits_nothing_more()
    {
        await SignInThroughFake();
        _time.Advance(TimeSpan.FromMinutes(5));

        var again = await SignInThroughFake(query: "country=CM&language=en&termsVersion=2026-12-20&referralCode=OTHER");

        Assert.Equal("http://localhost:5173/app", again.Location);
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM users"));
        Assert.Equal(2, await Scalar<int>("SELECT count(*)::int FROM sessions"));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM outbox_messages"));
        Assert.Equal("AWA123", await Scalar<string>("SELECT referral_code FROM user_registrations"));
        Assert.Equal("fr", await Scalar<string>("SELECT ui_language FROM users"));
    }

    // --- Départ invalide ---

    [Theory]
    [InlineData("language=fr&termsVersion=2026-12-20")]
    [InlineData("country=cm&language=fr&termsVersion=2026-12-20")]
    [InlineData("country=CMR&language=fr&termsVersion=2026-12-20")]
    [InlineData("country=CM&language=de&termsVersion=2026-12-20")]
    [InlineData("country=CM&language=fr")]
    [InlineData("country=CM&language=fr&termsVersion=")]
    [InlineData("country=CM&language=fr&termsVersion=0123456789012345678901234567890123")]
    [InlineData("country=CM&language=fr&termsVersion=2026-12-20&referralCode=AW%20A")]
    [InlineData("country=CM&language=fr&termsVersion=2026-12-20&referralCode=012345678901234567890123456789012")]
    public async Task R2_an_invalid_start_redirects_to_the_front_with_INVALID_REQUEST_and_sets_no_cookie(string query)
    {
        var start = await Get($"/api/v1/auth/google/start?{query}", cookie: null, _real);

        Assert.Equal(HttpStatusCode.Found, start.Status);
        Assert.Equal("http://localhost:5173/auth?error=INVALID_REQUEST", start.Location);
        Assert.Empty(start.SetCookies);
    }

    // --- Retour refusé ---

    [Fact]
    public async Task S1_when_the_visitor_cancels_at_google_the_callback_redirects_with_GOOGLE_CANCELLED_and_clears_the_state_cookie()
    {
        var (_, cookie) = await StartFlow(_real);

        var landing = await Get("/api/v1/auth/google/callback?error=access_denied", cookie, _real);

        Assert.Equal("http://localhost:5173/auth?error=GOOGLE_CANCELLED", landing.Location);
        Assert.Contains(landing.SetCookies, c => c.StartsWith("cvia_google=;", StringComparison.Ordinal));
        Assert.DoesNotContain(landing.SetCookies, c => c.StartsWith("cvia_at=", StringComparison.Ordinal));
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM users"));
    }

    [Fact]
    public async Task Another_google_error_is_GOOGLE_UNAVAILABLE()
    {
        var (_, cookie) = await StartFlow(_real);

        var landing = await Get("/api/v1/auth/google/callback?error=server_error", cookie, _real);

        Assert.Equal("http://localhost:5173/auth?error=GOOGLE_UNAVAILABLE", landing.Location);
    }

    [Fact]
    public async Task R1_a_state_that_is_not_the_one_of_the_cookie_is_refused_and_creates_nothing()
    {
        var (_, cookie) = await StartFlow(_real);

        var landing = await Get("/api/v1/auth/google/callback?code=fake&state=forged", cookie, _real);

        Assert.Equal("http://localhost:5173/auth?error=GOOGLE_STATE_INVALID", landing.Location);
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM users"));
        Assert.DoesNotContain(landing.SetCookies, c => c.StartsWith("cvia_at=", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("missing-cookie")]
    [InlineData("garbage-cookie")]
    [InlineData("tampered-cookie")]
    [InlineData("expired-cookie")]
    [InlineData("missing-code")]
    public async Task R1_a_missing_garbage_tampered_or_expired_state_cookie_or_a_missing_code_is_GOOGLE_STATE_INVALID(string scenario)
    {
        var (state, cookie) = await StartFlow(_real);
        var query = $"code=fake&state={Uri.EscapeDataString(state)}";
        string? sent = cookie;
        switch (scenario)
        {
            case "missing-cookie":
                sent = null;
                break;
            case "garbage-cookie":
                sent = "cvia_google=garbage";
                break;
            case "tampered-cookie":
                sent = cookie[..^3] + (cookie[^3] == 'A' ? "BBB" : "AAA");
                break;
            case "expired-cookie":
                _time.Advance(TimeSpan.FromMinutes(10) + TimeSpan.FromSeconds(1));
                break;
            default:
                query = $"state={Uri.EscapeDataString(state)}";
                break;
        }

        var landing = await Get($"/api/v1/auth/google/callback?{query}", sent, _real);

        Assert.Equal("http://localhost:5173/auth?error=GOOGLE_STATE_INVALID", landing.Location);
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM users"));
    }

    [Fact]
    public async Task The_state_cookie_is_single_use_it_is_cleared_after_the_callback()
    {
        var landing = await SignInThroughFake();

        Assert.Contains(landing.SetCookies, c => c.StartsWith("cvia_google=;", StringComparison.Ordinal));
    }

    // --- Refus du domaine, par redirection ---

    [Fact]
    public async Task UC008_A4_an_address_only_pending_on_a_phone_account_does_not_block_the_google_sign_in()
    {
        var other = Guid.CreateVersion7();
        await Execute($"INSERT INTO users (id, country_code, ui_language, phone_number, version) VALUES ('{other}', 'CM', 'fr', '+237699999999', 0)");
        await Execute($"INSERT INTO user_emails (user_id, email, verified_at) VALUES ('{other}', 'awa@gmail.com', NULL)");

        var landing = await SignInWith(new GoogleIdentity("sub-1", "awa@gmail.com", true));

        Assert.Equal("http://localhost:5173/app", landing.Location);
        Assert.Equal(2, await Scalar<int>("SELECT count(*)::int FROM users"));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM user_emails WHERE verified_at IS NOT NULL"));
    }

    [Fact]
    public async Task S6_an_email_already_used_by_another_google_account_redirects_with_EMAIL_ALREADY_USED_and_creates_nothing()
    {
        await SignInWith(new GoogleIdentity("sub-1", "awa@gmail.com", true));

        var landing = await SignInWith(new GoogleIdentity("sub-2", "Awa@Gmail.com", true));

        Assert.Equal("http://localhost:5173/auth?error=EMAIL_ALREADY_USED", landing.Location);
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM users"));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM sessions"));
        Assert.DoesNotContain(landing.SetCookies, c => c.StartsWith("cvia_at=", StringComparison.Ordinal));
    }

    [Fact]
    public async Task R7_an_email_google_did_not_verify_redirects_with_GOOGLE_EMAIL_NOT_VERIFIED()
    {
        var landing = await SignInWith(new GoogleIdentity("sub-1", "awa@gmail.com", false));

        Assert.Equal("http://localhost:5173/auth?error=GOOGLE_EMAIL_NOT_VERIFIED", landing.Location);
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM users"));
    }

    [Fact]
    public async Task S2_when_google_is_down_the_visitor_is_redirected_with_GOOGLE_UNAVAILABLE_and_nothing_is_created()
    {
        _google.IsDown = true;

        var landing = await SignInWith(identity: null);

        Assert.Equal("http://localhost:5173/auth?error=GOOGLE_UNAVAILABLE", landing.Location);
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM users"));
    }

    [Fact]
    public async Task R2_a_terms_version_that_is_not_the_current_one_redirects_with_TERMS_NOT_ACCEPTED()
    {
        var landing = await SignInThroughFake(query: "country=CM&language=fr&termsVersion=1999-01-01", factory: _real);

        Assert.Equal("http://localhost:5173/auth?error=TERMS_NOT_ACCEPTED", landing.Location);
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM users"));
    }

    [Fact]
    public async Task R3_a_country_that_is_not_open_redirects_with_COUNTRY_NOT_AVAILABLE_and_an_unknown_one_too()
    {
        var closed = await SignInThroughFake(query: "country=CI&language=fr&termsVersion=2026-12-20");
        var unknown = await SignInThroughFake(query: "country=ZZ&language=fr&termsVersion=2026-12-20");

        Assert.Equal("http://localhost:5173/auth?error=COUNTRY_NOT_AVAILABLE", closed.Location);
        Assert.Equal("http://localhost:5173/auth?error=COUNTRY_NOT_AVAILABLE", unknown.Location);
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM users"));
    }

    [Fact]
    public async Task A_returning_google_user_is_signed_in_even_when_the_terms_or_the_country_of_the_request_would_be_refused()
    {
        await SignInThroughFake();

        var again = await SignInThroughFake(query: "country=CI&language=en&termsVersion=1999-01-01");

        Assert.Equal("http://localhost:5173/app", again.Location);
    }

    // --- Pas de redirection ouverte ---

    [Fact]
    public async Task The_redirect_comes_from_the_configuration_never_from_the_host_header_or_a_returnUrl_parameter()
    {
        var (state, cookie) = await StartFlow(_real);

        var landing = await Get(
            $"/api/v1/auth/google/callback?code=fake&state={Uri.EscapeDataString(state)}&returnUrl=https://evil.example/steal",
            cookie, _real, host: "evil.example");
        var refused = await Get("/api/v1/auth/google/callback?error=access_denied", cookie: null, _real, host: "evil.example");

        Assert.Equal("http://localhost:5173/app", landing.Location);
        Assert.Equal("http://localhost:5173/auth?error=GOOGLE_CANCELLED", refused.Location);
    }

    [Fact]
    public async Task S8_two_simultaneous_callbacks_create_one_account_and_emit_one_UserRegistered()
    {
        var (state, cookie) = await StartFlow(_real);
        var path = $"/api/v1/auth/google/callback?code=fake&state={Uri.EscapeDataString(state)}";

        var landings = await Task.WhenAll(Get(path, cookie, _real), Get(path, cookie, _real));

        Assert.All(landings, l => Assert.Equal(HttpStatusCode.Found, l.Status));
        Assert.All(landings, l => Assert.True(
            l.Location is "http://localhost:5173/app" or "http://localhost:5173/auth?error=SIGN_IN_CONFLICT", l.Location));
        Assert.Contains(landings, l => l.Location == "http://localhost:5173/app");
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM users"));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM outbox_messages WHERE type = 'identity.user_registered'"));
    }

    // --- Mise en place ---

    private Task<Answer> SignInThroughFake(string query = StartQuery, CvIaApiFactory? factory = null) =>
        Flow(factory ?? _real, query);

    private Task<Answer> SignInWith(GoogleIdentity? identity)
    {
        if (identity is not null)
        {
            _google.Identity = identity;
        }

        return Flow(_configurable, StartQuery);
    }

    private static async Task<Answer> Flow(CvIaApiFactory factory, string query)
    {
        var (state, cookie) = await StartFlow(factory, query);
        return await Get($"/api/v1/auth/google/callback?code=fake&state={Uri.EscapeDataString(state)}", cookie, factory);
    }

    private static async Task<(string State, string Cookie)> StartFlow(CvIaApiFactory factory, string query = StartQuery)
    {
        var start = await Get($"/api/v1/auth/google/start?{query}", cookie: null, factory);
        Assert.Equal(HttpStatusCode.Found, start.Status);
        var state = System.Web.HttpUtility.ParseQueryString(new Uri(start.Location!).Query)["state"]!;
        var cookie = "cvia_google=" + CookieValue(Assert.Single(start.SetCookies, c => c.StartsWith("cvia_google=", StringComparison.Ordinal)));
        return (state, cookie);
    }

    private static string CookieValue(string setCookie) => setCookie.Split(';')[0][(setCookie.IndexOf('=') + 1)..];

    private static async Task<Answer> Get(string url, string? cookie, CvIaApiFactory factory, string? host = null)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        if (host is not null)
        {
            request.Headers.Host = host;
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var cookies = response.Headers.TryGetValues("Set-Cookie", out var values) ? values.ToList() : [];
        return new Answer(response.StatusCode, body, response.Headers.Location?.ToString(), cookies);
    }

    private async Task Execute(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private async Task<T> Scalar<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private async Task<DateTimeOffset> ScalarTime(string sql) => new(await Scalar<DateTime>(sql), TimeSpan.Zero);

    private sealed record Answer(HttpStatusCode Status, string Body, string? Location, List<string> SetCookies);
}