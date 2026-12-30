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

/// <summary>UC-005 et UC-006 en E2E : renouvellement, rejeu, déconnexion, avec les vrais cookies et la vraie base.</summary>
public sealed class RenewAndLogOutSessionTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private readonly RecordingOtpSender _sender = new();
    private readonly FakeTimeProvider _time = new(Start);
    private string _connectionString = null!;
    private CvIaApiFactory _factory = null!;
    private readonly ConcurrentWrite _concurrentWrite = new();
    private int _numbers;

    public async ValueTask InitializeAsync()
    {
        _connectionString = await postgres.CreateMigratedDatabase();
        _factory = new CvIaApiFactory(_connectionString, configureServices: services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_sender);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_time);
            services.AddSingleton(_concurrentWrite);
            var original = services.Single(d => d.ServiceType == typeof(ISessionRepository));
            services.Remove(original);
            services.AddScoped<ISessionRepository>(provider => new ConcurrentWriteSessions(
                (ISessionRepository)ActivatorUtilities.CreateInstance(provider, original.ImplementationType!), _concurrentWrite));
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task S1_a_valid_refresh_cookie_gives_a_new_access_and_a_new_refresh_cookie_and_no_token_in_the_body()
    {
        var session = await SignIn();
        _time.Advance(TimeSpan.FromMinutes(20));

        var answer = await Refresh(session.Refresh);

        Assert.Equal(HttpStatusCode.OK, answer.Status);
        using var body = JsonDocument.Parse(answer.Body);
        Assert.Equal(["accessTokenExpiresAt"], body.RootElement.EnumerateObject().Select(p => p.Name).ToArray());
        Assert.Equal(_time.GetUtcNow().AddMinutes(15), body.RootElement.GetProperty("accessTokenExpiresAt").GetDateTimeOffset());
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
        Assert.NotEqual(session.Refresh, CookieValue(refresh));
        Assert.DoesNotContain(CookieValue(access), answer.Body, StringComparison.Ordinal);
        Assert.DoesNotContain(CookieValue(refresh), answer.Body, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, (await Get("/api/v1/me", $"cvia_at={CookieValue(access)}")).Status);
        Assert.Equal(2, await Scalar<int>("SELECT count(*)::int FROM session_refresh_tokens"));
    }

    [Fact]
    public async Task S6_replaying_the_old_token_after_the_grace_is_a_401_that_ends_the_session_and_clears_both_cookies()
    {
        var session = await SignIn();
        _time.Advance(TimeSpan.FromHours(1));
        var renewed = await Refresh(session.Refresh);
        _time.Advance(TimeSpan.FromSeconds(61));

        var replay = await Refresh(session.Refresh);
        var newest = await Refresh(CookieValue(Assert.Single(renewed.SetCookies, c => c.StartsWith("cvia_rt=", StringComparison.Ordinal))));

        Assert.Equal((HttpStatusCode.Unauthorized, "SESSION_REVOKED"), (replay.Status, replay.Code));
        AssertCleared(replay);
        Assert.Equal((HttpStatusCode.Unauthorized, "SESSION_ENDED"), (newest.Status, newest.Code));
        AssertCleared(newest);
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM session_states WHERE step = 'revoked'"));
    }

    [Fact]
    public async Task R5_the_old_token_still_works_inside_the_60_second_grace()
    {
        var session = await SignIn();
        _time.Advance(TimeSpan.FromHours(1));
        await Refresh(session.Refresh);
        _time.Advance(TimeSpan.FromSeconds(59));

        Assert.Equal(HttpStatusCode.OK, (await Refresh(session.Refresh)).Status);
    }

    [Fact]
    public async Task R5_two_simultaneous_refreshes_with_the_same_token_never_log_the_user_out()
    {
        var session = await SignIn();
        _time.Advance(TimeSpan.FromHours(1));

        var answers = await Task.WhenAll(Refresh(session.Refresh), Refresh(session.Refresh));

        Assert.All(answers, a => Assert.True(a.Status is HttpStatusCode.OK or HttpStatusCode.Conflict, $"{a.Status} {a.Code}"));
        var winner = answers.First(a => a.Status == HttpStatusCode.OK);
        Assert.Equal(HttpStatusCode.OK, (await Refresh(CookieValue(Assert.Single(winner.SetCookies, c => c.StartsWith("cvia_rt=", StringComparison.Ordinal))))).Status);
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM session_states WHERE step = 'revoked'"));
    }

    [Fact]
    public async Task R2_the_refresh_token_is_accepted_just_before_30_days_and_refused_at_30_days()
    {
        var session = await SignIn();
        _time.Advance(TimeSpan.FromDays(30) - TimeSpan.FromMinutes(1));
        var renewed = await Refresh(session.Refresh);
        _time.Advance(TimeSpan.FromDays(30));

        var expired = await Refresh(CookieValue(Assert.Single(renewed.SetCookies, c => c.StartsWith("cvia_rt=", StringComparison.Ordinal))));

        Assert.Equal(HttpStatusCode.OK, renewed.Status);
        Assert.Equal((HttpStatusCode.Unauthorized, "SESSION_EXPIRED"), (expired.Status, expired.Code));
        AssertCleared(expired);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-token")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public async Task S5_a_missing_malformed_or_unknown_cookie_is_401_SESSION_INVALID_with_the_cookies_cleared(string? cookie)
    {
        await SignIn();

        var answer = await Refresh(cookie);

        Assert.Equal((HttpStatusCode.Unauthorized, "SESSION_INVALID"), (answer.Status, answer.Code));
        AssertCleared(answer);
    }

    [Fact]
    public async Task Refresh_without_the_CSRF_header_is_403_and_writes_nothing()
    {
        var session = await SignIn();

        var answer = await Send(HttpMethod.Post, "/api/v1/auth/session/refresh", $"cvia_rt={session.Refresh}", csrf: false);

        Assert.Equal(HttpStatusCode.Forbidden, answer.Status);
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM session_refresh_tokens"));
    }

    [Fact]
    public async Task The_refresh_token_is_read_from_the_cookie_only_never_from_the_body_or_a_header()
    {
        var session = await SignIn();

        var answer = await Send(
            HttpMethod.Post, "/api/v1/auth/session/refresh", cookie: null, csrf: true,
            json: $$"""{"refreshToken":"{{session.Refresh}}"}""", extraHeader: ("Authorization", "Bearer " + session.Refresh));

        Assert.Equal((HttpStatusCode.Unauthorized, "SESSION_INVALID"), (answer.Status, answer.Code));
    }

    [Fact]
    public async Task S9_two_sessions_of_the_same_account_renew_independently()
    {
        var first = await SignIn();
        var second = await SignIn();
        _time.Advance(TimeSpan.FromHours(1));

        await Refresh(first.Refresh);
        _time.Advance(TimeSpan.FromSeconds(120));
        var replay = await Refresh(first.Refresh);

        Assert.Equal("SESSION_REVOKED", replay.Code);
        Assert.Equal(HttpStatusCode.OK, (await Refresh(second.Refresh)).Status);
    }

    [Fact]
    public async Task A_verification_with_stale_session_cookies_is_not_blocked_by_them()
    {
        var device = await RequestCode();
        var stale = "cvia_at=" + CvIaApiFactory.CreateToken(Guid.CreateVersion7(), TimeSpan.FromMinutes(-10)) + "; cvia_rt=AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

        var answer = await Post("/api/v1/auth/otp/verify", $$"""{"phoneNumber":"+237{{_lastNumber}}","code":"{{_sender.Sent[^1].Code}}"}""", $"{device}; {stale}");

        Assert.Equal(HttpStatusCode.OK, answer.Status);
    }

    [Fact]
    public async Task A_verification_with_a_garbage_access_cookie_is_not_a_401()
    {
        var device = await RequestCode();

        var answer = await Post("/api/v1/auth/otp/verify", $$"""{"phoneNumber":"+237{{_lastNumber}}","code":"{{_sender.Sent[^1].Code}}"}""", $"{device}; cvia_at=garbage");

        Assert.Equal(HttpStatusCode.OK, answer.Status);
    }

    [Fact]
    public async Task A_wrong_code_with_an_expired_access_cookie_is_the_business_refusal_not_a_401()
    {
        var device = await RequestCode();
        var stale = "cvia_at=" + CvIaApiFactory.CreateToken(Guid.CreateVersion7(), TimeSpan.FromMinutes(-10));

        var answer = await Post("/api/v1/auth/otp/verify", $$"""{"phoneNumber":"+237{{_lastNumber}}","code":"000000"}""", $"{device}; {stale}");

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "OTP_INVALID"), (answer.Status, answer.Code));
    }

    // --- UC-006 ---

    [Fact]
    public async Task S3_logging_out_answers_204_clears_both_cookies_and_the_token_can_no_longer_renew()
    {
        var session = await SignIn();

        var answer = await LogOut(session.Refresh);
        var renewal = await Refresh(session.Refresh);

        Assert.Equal(HttpStatusCode.NoContent, answer.Status);
        AssertCleared(answer);
        Assert.DoesNotContain(answer.SetCookies, c => c.StartsWith("cvia_device=", StringComparison.Ordinal));
        Assert.Equal((HttpStatusCode.Unauthorized, "SESSION_ENDED"), (renewal.Status, renewal.Code));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM session_states WHERE step = 'logged_out'"));
    }

    [Fact]
    public async Task S4_logging_out_twice_answers_204_both_times_and_writes_one_step()
    {
        var session = await SignIn();

        var first = await LogOut(session.Refresh);
        var second = await LogOut(session.Refresh);

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NoContent), (first.Status, second.Status));
        AssertCleared(second);
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM session_states WHERE step = 'logged_out'"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-token")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public async Task R5_logging_out_without_a_known_session_is_still_204_and_clears_the_cookies(string? cookie)
    {
        var answer = await LogOut(cookie);

        Assert.Equal(HttpStatusCode.NoContent, answer.Status);
        AssertCleared(answer);
    }

    [Fact]
    public async Task R4_logging_out_works_with_an_expired_access_token_and_an_expired_session()
    {
        var session = await SignIn();
        _time.Advance(TimeSpan.FromDays(45));

        var answer = await Send(HttpMethod.Delete, "/api/v1/auth/session", $"cvia_at={session.Access}; cvia_rt={session.Refresh}", csrf: true);

        Assert.Equal(HttpStatusCode.NoContent, answer.Status);
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM session_states WHERE step = 'logged_out'"));
    }

    [Fact]
    public async Task S2_logging_out_one_session_leaves_the_other_one_renewable()
    {
        var first = await SignIn();
        var second = await SignIn();

        await LogOut(first.Refresh);

        Assert.Equal(HttpStatusCode.OK, (await Refresh(second.Refresh)).Status);
    }

    [Fact]
    public async Task Logging_out_without_the_CSRF_header_is_403_and_the_session_stays_open()
    {
        var session = await SignIn();

        var answer = await Send(HttpMethod.Delete, "/api/v1/auth/session", $"cvia_rt={session.Refresh}", csrf: false);

        Assert.Equal(HttpStatusCode.Forbidden, answer.Status);
        Assert.Equal(HttpStatusCode.OK, (await Refresh(session.Refresh)).Status);
    }

    [Fact]
    public async Task M1_logging_out_over_a_concurrent_write_on_the_session_still_ends_it_answers_204_and_clears_the_cookies()
    {
        var session = await SignIn();
        _concurrentWrite.Run = () => Execute("UPDATE sessions SET version = version + 1");

        var answer = await LogOut(session.Refresh);
        var renewal = await Refresh(session.Refresh);

        Assert.Equal(HttpStatusCode.NoContent, answer.Status);
        AssertCleared(answer);
        Assert.Equal((HttpStatusCode.Unauthorized, "SESSION_ENDED"), (renewal.Status, renewal.Code));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM session_states WHERE step = 'logged_out'"));
    }

    [Fact]
    public async Task M1_a_logout_racing_a_refresh_answers_204_with_cleared_cookies_and_no_refresh_works_afterwards()
    {
        for (var attempt = 0; attempt < 6; attempt++)
        {
            var session = await SignIn();
            _time.Advance(TimeSpan.FromHours(1));

            var racing = await Task.WhenAll(Refresh(session.Refresh), LogOut(session.Refresh));
            var refreshed = racing[0];
            var loggedOut = racing[1];

            Assert.Equal(HttpStatusCode.NoContent, loggedOut.Status);
            AssertCleared(loggedOut);
            Assert.Equal((HttpStatusCode.Unauthorized, "SESSION_ENDED"), ((await Refresh(session.Refresh)).Status, (await Refresh(session.Refresh)).Code));
            if (refreshed.Status == HttpStatusCode.OK)
            {
                var newest = CookieValue(Assert.Single(refreshed.SetCookies, c => c.StartsWith("cvia_rt=", StringComparison.Ordinal)));
                Assert.Equal(HttpStatusCode.Unauthorized, (await Refresh(newest)).Status);
            }
        }
    }

    // --- I1 : refresh et logout ont leur politique, hors de auth-ip ---

    [Fact]
    public async Task I1_more_than_30_refreshes_without_cookie_from_one_address_block_neither_a_valid_refresh_nor_a_sign_in()
    {
        var session = await SignIn();

        for (var call = 0; call < 35; call++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await Refresh(null)).Status);
        }

        var refreshed = await Refresh(session.Refresh);
        var next = await SignIn();

        Assert.Equal(HttpStatusCode.OK, refreshed.Status);
        Assert.False(string.IsNullOrEmpty(next.Access));
    }

    [Fact]
    public async Task I1_a_refresh_cookie_is_limited_to_10_calls_a_minute_and_the_11th_is_a_429()
    {
        var session = await SignIn();

        var statuses = new List<HttpStatusCode>();
        for (var call = 0; call < 11; call++)
        {
            statuses.Add((await Refresh(session.Refresh)).Status);
        }

        Assert.Equal(10, statuses.Count(s => s != HttpStatusCode.TooManyRequests));
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[^1]);
    }

    // --- Mise en place ---

    private async Task Execute(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Une écriture concurrente armée par le test : elle passe une seule fois, juste après la lecture de la session.</summary>
    private sealed class ConcurrentWrite
    {
        public Func<Task>? Run { get; set; }
    }

    private sealed class ConcurrentWriteSessions(ISessionRepository inner, ConcurrentWrite concurrent) : ISessionRepository
    {
        public async Task<Session?> FindByRefreshTokenHash(byte[] tokenHash, CancellationToken cancellationToken)
        {
            var session = await inner.FindByRefreshTokenHash(tokenHash, cancellationToken);
            if (concurrent.Run is { } run)
            {
                concurrent.Run = null;
                await run();
            }

            return session;
        }

        public Task Save(Session session, CancellationToken cancellationToken) => inner.Save(session, cancellationToken);
    }

    private async Task<string> RequestCode()
    {
        var number = $"6{++_numbers:D8}";
        var body = $$"""{"countryCode":"CM","nationalNumber":"{{number}}","channel":"whatsapp","uiLanguage":"fr","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""";
        var answer = await Post("/api/v1/auth/otp/request", body, cookie: null);
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        _lastNumber = number;
        return "cvia_device=" + CookieValue(Assert.Single(answer.SetCookies, c => c.StartsWith("cvia_device=", StringComparison.Ordinal)));
    }

    private string _lastNumber = "";

    private async Task<(string Access, string Refresh)> SignIn()
    {
        var device = await RequestCode();
        var answer = await Post(
            "/api/v1/auth/otp/verify", $$"""{"phoneNumber":"+237{{_lastNumber}}","code":"{{_sender.Sent[^1].Code}}"}""", device);
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        return (
            CookieValue(Assert.Single(answer.SetCookies, c => c.StartsWith("cvia_at=", StringComparison.Ordinal))),
            CookieValue(Assert.Single(answer.SetCookies, c => c.StartsWith("cvia_rt=", StringComparison.Ordinal))));
    }

    private Task<Answer> Refresh(string? refreshCookie) =>
        Send(HttpMethod.Post, "/api/v1/auth/session/refresh", refreshCookie is null ? null : $"cvia_rt={refreshCookie}", csrf: true);

    private Task<Answer> LogOut(string? refreshCookie) =>
        Send(HttpMethod.Delete, "/api/v1/auth/session", refreshCookie is null ? null : $"cvia_rt={refreshCookie}", csrf: true);

    private Task<Answer> Post(string url, string json, string? cookie) => Send(HttpMethod.Post, url, cookie, csrf: true, json);

    private Task<Answer> Get(string url, string? cookie) => Send(HttpMethod.Get, url, cookie, csrf: true);

    private static string CookieValue(string setCookie) => setCookie.Split(';')[0][(setCookie.IndexOf('=') + 1)..];

    private static void AssertCleared(Answer answer)
    {
        var access = Assert.Single(answer.SetCookies, c => c.StartsWith("cvia_at=;", StringComparison.Ordinal));
        var refresh = Assert.Single(answer.SetCookies, c => c.StartsWith("cvia_rt=;", StringComparison.Ordinal));
        Assert.Contains("path=/api;", access + ";", StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/v1/auth/session", refresh, StringComparison.OrdinalIgnoreCase);
        Assert.All(new[] { access, refresh }, c => Assert.Contains("expires=thu, 01 jan 1970", c, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<Answer> Send(
        HttpMethod method, string url, string? cookie, bool csrf, string? json = null, (string Name, string Value)? extraHeader = null)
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

        if (extraHeader is { } header)
        {
            request.Headers.Add(header.Name, header.Value);
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        string? code = null;
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            using var problem = JsonDocument.Parse(body);
            code = problem.RootElement.TryGetProperty("code", out var c) ? c.GetString() : null;
        }

        var cookies = response.Headers.TryGetValues("Set-Cookie", out var values) ? values.ToList() : [];
        return new Answer(response.StatusCode, body, code, cookies);
    }

    private async Task<T> Scalar<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private sealed record Answer(HttpStatusCode Status, string Body, string? Code, List<string> SetCookies);
}