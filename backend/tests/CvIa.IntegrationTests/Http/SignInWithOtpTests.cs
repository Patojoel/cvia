using System.Net;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-003 en E2E : demande d'un code, vérification, cookies, GET /me, événements de l'outbox.</summary>
public sealed class SignInWithOtpTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Phone = "+237612345678";
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private readonly RecordingOtpSender _sender = new();
    private readonly FakeTimeProvider _time = new(Start);
    private string _connectionString = null!;
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        _connectionString = await postgres.CreateMigratedDatabase();
        _factory = new CvIaApiFactory(_connectionString, configureServices: services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_sender);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_time);
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task S7_the_right_code_creates_the_account_opens_the_session_and_sets_both_cookies()
    {
        var device = await RequestCode();

        var answer = await Verify(Phone, LastCode(), device);

        Assert.Equal(HttpStatusCode.OK, answer.Status);
        using var body = JsonDocument.Parse(answer.Body);
        Assert.Equal(["accessTokenExpiresAt", "uiLanguage", "userId"], body.RootElement.EnumerateObject().Select(p => p.Name).Order().ToArray());
        Assert.Equal("fr", body.RootElement.GetProperty("uiLanguage").GetString());
        Assert.Equal(Start.AddMinutes(15), body.RootElement.GetProperty("accessTokenExpiresAt").GetDateTimeOffset());
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM users"));
        Assert.Equal(Phone, await Scalar<string>("SELECT phone_number FROM users"));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM sessions"));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM session_refresh_tokens"));
    }

    [Fact]
    public async Task The_cookies_carry_the_tokens_with_the_right_attributes_and_the_body_carries_none()
    {
        var answer = await SignIn();

        var access = Assert.Single(answer.SetCookies, c => c.StartsWith("cvia_at=", StringComparison.Ordinal));
        var refresh = Assert.Single(answer.SetCookies, c => c.StartsWith("cvia_rt=", StringComparison.Ordinal));
        foreach (var cookie in new[] { access, refresh })
        {
            Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("path=/api;", access + ";", StringComparison.OrdinalIgnoreCase);
        Assert.Contains($"max-age={15 * 60}", access, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/v1/auth/session", refresh, StringComparison.OrdinalIgnoreCase);
        Assert.Contains($"max-age={30 * 24 * 3600}", refresh, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(CookieValue(access), answer.Body, StringComparison.Ordinal);
        Assert.DoesNotContain(CookieValue(refresh), answer.Body, StringComparison.Ordinal);
        Assert.Equal(3, CookieValue(access).Split('.').Length);
    }

    [Fact]
    public async Task The_refresh_token_is_stored_only_as_a_hash()
    {
        var answer = await SignIn();

        var refresh = CookieValue(Assert.Single(answer.SetCookies, c => c.StartsWith("cvia_rt=", StringComparison.Ordinal)));
        Assert.Equal(43, refresh.Length);
        var stored = await Scalar<byte[]>("SELECT token_hash FROM session_refresh_tokens");
        Assert.Equal(32, stored.Length);
        Assert.NotEqual(Convert.FromBase64String(refresh.Replace('-', '+').Replace('_', '/') + "="), stored);
        Assert.Equal(Start.AddDays(30), await ScalarTime("SELECT expires_at FROM session_refresh_tokens"));
    }

    [Fact]
    public async Task S7_the_new_account_keeps_the_context_of_the_request_the_consent_and_the_referral_code()
    {
        var answer = await SignIn("en", "AWA123");

        Assert.Equal(HttpStatusCode.OK, answer.Status);
        Assert.Equal("CM", await Scalar<string>("SELECT country_code FROM users"));
        Assert.Equal("en", await Scalar<string>("SELECT ui_language FROM users"));
        Assert.Equal(CvIaApiFactory.TermsVersion, await Scalar<string>("SELECT terms_version FROM user_registrations"));
        Assert.Equal(Start, await ScalarTime("SELECT terms_accepted_at FROM user_registrations"));
        Assert.Equal("AWA123", await Scalar<string>("SELECT referral_code FROM user_registrations"));
    }

    [Fact]
    public async Task S7_the_creation_writes_UserRegistered_and_PhoneNumberVerified_to_the_outbox_without_the_number()
    {
        await SignIn();

        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM outbox_messages WHERE type = 'identity.user_registered'"));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM outbox_messages WHERE type = 'identity.phone_number_verified'"));
        var payloads = await Scalar<string>("SELECT string_agg(payload::text, ' ') FROM outbox_messages");
        Assert.DoesNotContain("612345678", payloads, StringComparison.Ordinal);
        Assert.Contains("\"SignUpMethod\":\"phone\"", payloads.Replace(" ", ""), StringComparison.Ordinal);
    }

    [Fact]
    public async Task S9_a_returning_user_is_signed_in_with_a_new_session_and_nothing_is_created_or_emitted()
    {
        var device = await RequestCode();
        await Verify(Phone, LastCode(), device);
        _time.Advance(TimeSpan.FromMinutes(2));
        await Post("/api/v1/auth/otp/request", RequestBody(), device);

        var answer = await Verify(Phone, LastCode(), device);

        Assert.Equal(HttpStatusCode.OK, answer.Status);
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM users"));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM user_registrations"));
        Assert.Equal(2, await Scalar<int>("SELECT count(*)::int FROM sessions"));
        Assert.Equal(2, await Scalar<int>("SELECT count(*)::int FROM outbox_messages"));
    }

    [Fact]
    public async Task GET_me_with_the_session_cookie_returns_the_profile_and_never_the_fingerprint()
    {
        var answer = await SignIn();
        var userId = JsonDocument.Parse(answer.Body).RootElement.GetProperty("userId").GetString();

        var me = await Get("/api/v1/me", CookieHeader(answer));

        Assert.Equal(HttpStatusCode.OK, me.Status);
        using var profile = JsonDocument.Parse(me.Body);
        Assert.Equal(["countryCode", "email", "emailVerified", "hasGoogleSignIn", "id", "isAdmin", "phoneNumber", "uiLanguage"],
            profile.RootElement.EnumerateObject().Select(p => p.Name).Order().ToArray());
        Assert.Equal(userId, profile.RootElement.GetProperty("id").GetString());
        Assert.Equal("CM", profile.RootElement.GetProperty("countryCode").GetString());
        Assert.Equal(Phone, profile.RootElement.GetProperty("phoneNumber").GetString());
        Assert.Equal(JsonValueKind.Null, profile.RootElement.GetProperty("email").ValueKind);
        Assert.False(profile.RootElement.GetProperty("hasGoogleSignIn").GetBoolean());
    }

    [Fact]
    public async Task GET_me_without_a_token_is_401_and_with_an_expired_access_token_is_401()
    {
        var answer = await SignIn();

        Assert.Equal(HttpStatusCode.Unauthorized, (await Get("/api/v1/me", cookie: null)).Status);
        _time.Advance(TimeSpan.FromMinutes(15) + TimeSpan.FromMinutes(1));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Get("/api/v1/me", CookieHeader(answer))).Status);
    }

    [Fact]
    public async Task UC010_R4_GET_me_for_an_account_that_no_longer_exists_is_401()
    {
        await using var real = new CvIaApiFactory(_connectionString);
        using var client = real.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me");
        request.Headers.Add("Authorization", "Bearer " + CvIaApiFactory.CreateToken(Guid.CreateVersion7()));

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task S2_a_wrong_code_is_refused_with_the_remaining_attempts_and_the_third_locks_the_number()
    {
        var device = await RequestCode();

        var first = await Verify(Phone, "000000", device);
        var second = await Verify(Phone, "000000", device);
        var third = await Verify(Phone, "000000", device);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "OTP_INVALID", 2), (first.Status, first.Code, first.RemainingAttempts));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "OTP_INVALID", 1), (second.Status, second.Code, second.RemainingAttempts));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PHONE_NUMBER_LOCKED", 900), (third.Status, third.Code, third.RetryAfterSeconds));
        Assert.Equal(3, await Scalar<int>("SELECT count(*)::int FROM one_time_code_completed_steps WHERE outcome = 'rejected'"));
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM users"));
    }

    [Fact]
    public async Task S2_once_locked_even_the_right_code_is_refused_until_the_lockout_ends()
    {
        var device = await RequestCode();
        var right = LastCode();
        for (var i = 0; i < 3; i++)
        {
            await Verify(Phone, "000000", device);
        }

        var locked = await Verify(Phone, right, device);
        _time.Advance(TimeSpan.FromMinutes(15));
        var after = await Verify(Phone, right, device);

        Assert.Equal("PHONE_NUMBER_LOCKED", locked.Code);
        Assert.Equal("OTP_EXPIRED", after.Code);
    }

    [Fact]
    public async Task S5_the_code_is_valid_just_before_five_minutes_and_expired_at_exactly_five_minutes()
    {
        var device = await RequestCode();
        var code = LastCode();
        _time.Advance(TimeSpan.FromSeconds(300));

        var expired = await Verify(Phone, code, device);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "OTP_EXPIRED"), (expired.Status, expired.Code));
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM users"));
    }

    [Fact]
    public async Task S5_one_second_before_the_end_the_code_still_works()
    {
        var device = await RequestCode();
        var code = LastCode();
        _time.Advance(TimeSpan.FromSeconds(299));

        Assert.Equal(HttpStatusCode.OK, (await Verify(Phone, code, device)).Status);
    }

    [Fact]
    public async Task A_number_that_never_asked_for_a_code_gets_OTP_EXPIRED_like_an_expired_one()
    {
        var answer = await Verify("+237699999999", "123456", device: null);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "OTP_EXPIRED"), (answer.Status, answer.Code));
    }

    [Fact]
    public async Task S6_only_the_latest_code_counts_the_replaced_one_is_a_wrong_code()
    {
        var device = await RequestCode();
        var old = LastCode();
        _time.Advance(TimeSpan.FromSeconds(60));
        await Post("/api/v1/auth/otp/request", RequestBody(), device);
        var latest = LastCode();

        var withOld = await Verify(Phone, old, device);
        var withLatest = await Verify(Phone, latest, device);

        Assert.Equal("OTP_INVALID", withOld.Code);
        Assert.Equal(HttpStatusCode.OK, withLatest.Status);
    }

    [Fact]
    public async Task R11_the_same_device_can_replay_the_confirmed_code_for_60_seconds_then_it_is_no_longer_valid()
    {
        var device = await RequestCode();
        var code = LastCode();
        await Verify(Phone, code, device);

        _time.Advance(TimeSpan.FromSeconds(59));
        var replay = await Verify(Phone, code, device);
        _time.Advance(TimeSpan.FromSeconds(1));
        var late = await Verify(Phone, code, device);

        Assert.Equal(HttpStatusCode.OK, replay.Status);
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "OTP_NO_LONGER_VALID"), (late.Status, late.Code));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM users"));
    }

    [Fact]
    public async Task R12_another_device_cannot_replay_a_used_code_and_is_told_it_expired()
    {
        var device = await RequestCode();
        var code = LastCode();
        await Verify(Phone, code, device);

        var other = await Verify(Phone, code, await RequestCode(number: "699999999"));

        Assert.Equal("OTP_EXPIRED", other.Code);
    }

    [Fact]
    public async Task I2_three_wrong_codes_from_another_device_neither_lock_the_number_nor_count_and_the_real_device_still_signs_in()
    {
        var device = await RequestCode();
        var code = LastCode();
        var attacker = await RequestCode(number: "699999999");

        var attempts = new[] { await Verify(Phone, "000000", attacker), await Verify(Phone, "000000", attacker), await Verify(Phone, "000000", attacker) };
        var real = await Verify(Phone, code, device);

        Assert.All(attempts, a => Assert.Equal((HttpStatusCode.UnprocessableEntity, "OTP_EXPIRED"), (a.Status, a.Code)));
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM one_time_code_completed_steps WHERE outcome = 'rejected'"));
        Assert.Equal(HttpStatusCode.OK, real.Status);
    }

    [Fact]
    public async Task I2_three_wrong_codes_without_any_device_cookie_do_not_count_either()
    {
        var device = await RequestCode();
        var code = LastCode();

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal("OTP_EXPIRED", (await Verify(Phone, "000000", device: null)).Code);
        }

        Assert.Equal(HttpStatusCode.OK, (await Verify(Phone, code, device)).Status);
    }

    [Fact]
    public async Task M1_a_replay_at_40_seconds_by_the_same_device_with_another_code_is_no_longer_valid()
    {
        var device = await RequestCode();
        await Verify(Phone, LastCode(), device);

        _time.Advance(TimeSpan.FromSeconds(40));
        var replay = await Verify(Phone, "000000", device);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "OTP_NO_LONGER_VALID"), (replay.Status, replay.Code));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM users"));
    }

    [Fact]
    public async Task S10_two_simultaneous_verifications_create_one_account_and_one_PhoneNumberVerified()
    {
        var device = await RequestCode();
        var code = LastCode();

        var answers = await Task.WhenAll(Verify(Phone, code, device), Verify(Phone, code, device));

        Assert.All(answers, a => Assert.Equal(HttpStatusCode.OK, a.Status));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM users"));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM outbox_messages WHERE type = 'identity.phone_number_verified'"));
    }

    [Theory]
    [InlineData("""{"code":"123456"}""")]
    [InlineData("""{"phoneNumber":"0612345678","code":"123456"}""")]
    [InlineData("""{"phoneNumber":"+237612345678","code":"12345"}""")]
    [InlineData("""{"phoneNumber":"+237612345678","code":"12345a"}""")]
    [InlineData("""{"phoneNumber":"+237612345678","code":"123456","referralCode":"a b"}""")]
    [InlineData("""{"phoneNumber":"+237612345678","code":"123456","extra":1}""")]
    public async Task An_invalid_body_is_a_400_and_changes_nothing(string json)
    {
        var answer = await Post("/api/v1/auth/otp/verify", json, cookie: null);

        Assert.Equal(HttpStatusCode.BadRequest, answer.Status);
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM one_time_code_states"));
    }

    [Fact]
    public async Task A_verification_without_the_CSRF_header_is_403()
    {
        var answer = await Post("/api/v1/auth/otp/verify", VerifyBody(Phone, "123456"), cookie: null, csrf: false);

        Assert.Equal(HttpStatusCode.Forbidden, answer.Status);
    }

    [Fact]
    public async Task A_browser_over_plain_http_signs_in_and_reads_GET_me_with_only_the_cookies_it_received()
    {
        await using var dev = new CvIaApiFactory(_connectionString, configureServices: Services, settings: DevCookieSettings);
        using var browser = dev.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true, BaseAddress = new Uri("http://localhost") });

        using var request = await browser.SendAsync(Json(HttpMethod.Post, "/api/v1/auth/otp/request", RequestBody()), TestContext.Current.CancellationToken);
        using var verify = await browser.SendAsync(
            Json(HttpMethod.Post, "/api/v1/auth/otp/verify", VerifyBody(Phone, LastCode())), TestContext.Current.CancellationToken);
        using var me = await browser.SendAsync(new HttpRequestMessage(HttpMethod.Get, "/api/v1/me"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, request.StatusCode);
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public void Development_settings_do_not_require_secure_cookies_so_http_browsers_keep_the_session()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.Development.json");
        using var settings = JsonDocument.Parse(File.ReadAllText(path));

        Assert.False(settings.RootElement.GetProperty("Identity").GetProperty("Cookies").GetProperty("Secure").GetBoolean());
    }

    // --- Mise en place ---

    private static readonly Dictionary<string, string> DevCookieSettings = new() { ["Identity:Cookies:Secure"] = "false" };

    private void Services(IServiceCollection services)
    {
        services.RemoveAll<IOtpSender>();
        services.AddSingleton<IOtpSender>(_sender);
        services.RemoveAll<TimeProvider>();
        services.AddSingleton<TimeProvider>(_time);
    }

    private static HttpRequestMessage Json(HttpMethod method, string url, string json)
    {
        var request = new HttpRequestMessage(method, url) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };
        request.Headers.Add("X-CvIa-Request", "1");
        return request;
    }

    private string LastCode() => _sender.Sent[^1].Code;

    private async Task<Answer> SignIn(string language = "fr", string? referralCode = null)
    {
        var device = await RequestCode(language);
        return await Verify(Phone, LastCode(), device, referralCode);
    }

    private async Task<string> RequestCode(string language = "fr", string number = "612345678")
    {
        var answer = await Post("/api/v1/auth/otp/request", RequestBody(language, number), cookie: null);
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        return "cvia_device=" + CookieValue(Assert.Single(answer.SetCookies, c => c.StartsWith("cvia_device=", StringComparison.Ordinal)));
    }

    private static string RequestBody(string language = "fr", string number = "612345678") =>
        $$"""{"countryCode":"CM","nationalNumber":"{{number}}","channel":"whatsapp","uiLanguage":"{{language}}","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""";

    private static string VerifyBody(string phone, string code, string? referralCode = null) =>
        referralCode is null
            ? $$"""{"phoneNumber":"{{phone}}","code":"{{code}}"}"""
            : $$"""{"phoneNumber":"{{phone}}","code":"{{code}}","referralCode":"{{referralCode}}"}""";

    private Task<Answer> Verify(string phone, string code, string? device, string? referralCode = null) =>
        Post("/api/v1/auth/otp/verify", VerifyBody(phone, code, referralCode), device);

    private static string CookieValue(string setCookie) => setCookie.Split(';')[0][(setCookie.IndexOf('=') + 1)..];

    private static string CookieHeader(Answer answer) =>
        string.Join("; ", answer.SetCookies
            .Where(c => c.StartsWith("cvia_at=", StringComparison.Ordinal) || c.StartsWith("cvia_rt=", StringComparison.Ordinal))
            .Select(c => c.Split(';')[0]));

    private Task<Answer> Post(string url, string json, string? cookie, bool csrf = true) => Send(HttpMethod.Post, url, json, cookie, csrf);

    private Task<Answer> Get(string url, string? cookie) => Send(HttpMethod.Get, url, json: null, cookie, csrf: true);

    private async Task<Answer> Send(HttpMethod method, string url, string? json, string? cookie, bool csrf)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(method, url);
        if (json is not null)
        {
            request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        }

        if (csrf)
        {
            request.Headers.Add("X-CvIa-Request", "1");
        }

        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        string? code = null;
        int? retryAfter = null;
        int? remaining = null;
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            using var problem = JsonDocument.Parse(body);
            code = problem.RootElement.TryGetProperty("code", out var c) ? c.GetString() : null;
            retryAfter = problem.RootElement.TryGetProperty("retryAfterSeconds", out var r) ? r.GetInt32() : null;
            remaining = problem.RootElement.TryGetProperty("remainingAttempts", out var a) ? a.GetInt32() : null;
        }

        var cookies = response.Headers.TryGetValues("Set-Cookie", out var values) ? values.ToList() : [];
        return new Answer(response.StatusCode, body, code, retryAfter, remaining, cookies);
    }

    private async Task<T> Scalar<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private async Task<DateTimeOffset> ScalarTime(string sql) => new(await Scalar<DateTime>(sql), TimeSpan.Zero);

    private sealed record Answer(
        HttpStatusCode Status, string Body, string? Code, int? RetryAfterSeconds, int? RemainingAttempts, List<string> SetCookies);
}