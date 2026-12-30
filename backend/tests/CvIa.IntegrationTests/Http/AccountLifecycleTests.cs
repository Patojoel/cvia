using System.Net;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Infrastructure.Identity.Deletion;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// UC-010 (supprimer son compte), UC-011 (effacement à 30 jours), UC-013 (lier Google) et UC-007b (changer de pays) en E2E,
/// sur la vraie base.
/// </summary>
public sealed class AccountLifecycleTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Number = "612345678";
    private const string E164 = "+237612345678";

    private readonly RecordingOtpSender _otp = new();
    private readonly ConfigurableGoogleIdentityProvider _google = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero));
    private string _connectionString = null!;
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        _connectionString = await postgres.CreateMigratedDatabase();
        _factory = new CvIaApiFactory(_connectionString, configureServices: services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_otp);
            services.RemoveAll<IGoogleIdentityProvider>();
            services.AddSingleton<IGoogleIdentityProvider>(_google);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_time);
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    // --- UC-010 : suppression par SMS ---

    [Fact]
    public async Task UC010_an_account_confirms_with_the_SMS_code_is_blocked_at_once_and_its_cookies_are_cleared()
    {
        var session = await SignInWithNumber();
        _time.Advance(TimeSpan.FromMinutes(2));

        var requested = await Send(HttpMethod.Post, "/api/v1/me/deletion/code", session.Cookies, """{"channel":"whatsapp"}""");
        Assert.Equal(HttpStatusCode.OK, requested.Status);
        var message = _otp.Sent[^1];
        Assert.Equal(E164, message.Phone.Value);
        Assert.Equal(OneTimeCodePurpose.DeleteAccount, message.Purpose);

        var deleted = await Send(HttpMethod.Post, "/api/v1/me/deletion", session.Cookies, $$"""{"code":"{{message.Code}}"}""");

        Assert.Equal(HttpStatusCode.OK, deleted.Status);
        using (var body = JsonDocument.Parse(deleted.Body))
        {
            Assert.Equal(_time.GetUtcNow().AddDays(30), body.RootElement.GetProperty("purgeAfter").GetDateTimeOffset());
        }

        Assert.Contains(deleted.SetCookies, c => c.StartsWith("cvia_at=;", StringComparison.Ordinal));
        Assert.Contains(deleted.SetCookies, c => c.StartsWith("cvia_rt=;", StringComparison.Ordinal));
        Assert.Equal("sms", await Scalar<string>($"SELECT confirmed_by FROM user_deletions WHERE user_id = '{session.UserId}'"));
    }

    [Fact]
    public async Task UC010_R4_after_the_deletion_the_old_token_the_refresh_and_a_new_sign_in_are_refused()
    {
        var session = await SignInWithNumber();
        await DeleteBySms(session);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(HttpMethod.Get, "/api/v1/me", session.Cookies, json: null)).Status);

        var renewed = await Send(HttpMethod.Post, "/api/v1/auth/session/refresh", $"cvia_rt={session.Refresh}", json: null);
        Assert.Equal((HttpStatusCode.Unauthorized, "ACCOUNT_DELETION_PENDING"), (renewed.Status, renewed.Code));
        Assert.Equal(0, await Scalar<int>(
            $"SELECT count(*)::int FROM sessions s WHERE s.user_id = '{session.UserId}' AND NOT EXISTS (SELECT 1 FROM session_completed_steps c WHERE c.session_id = s.id)"));

        _time.Advance(TimeSpan.FromMinutes(2));
        var signIn = await SignInAnswer();
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ACCOUNT_DELETION_PENDING"), (signIn.Status, signIn.Code));
    }

    [Fact]
    public async Task UC010_a_sign_in_code_cannot_confirm_a_deletion()
    {
        var session = await SignInWithNumber();
        _time.Advance(TimeSpan.FromMinutes(2));
        await Send(HttpMethod.Post, "/api/v1/auth/otp/request", session.Device, SignInRequestBody());

        var deleted = await Send(HttpMethod.Post, "/api/v1/me/deletion", session.Cookies, $$"""{"code":"{{_otp.Sent[^1].Code}}"}""");

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "OTP_EXPIRED"), (deleted.Status, deleted.Code));
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM user_deletions"));
    }

    [Fact]
    public async Task UC010_R2_an_account_without_a_number_is_sent_to_google_and_gets_no_code()
    {
        var (_, access) = await AGoogleAccount("google-sub-1");

        var requested = await Send(HttpMethod.Post, "/api/v1/me/deletion/code", $"cvia_at={access}", """{"channel":"whatsapp"}""");

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "DELETION_REQUIRES_GOOGLE"), (requested.Status, requested.Code));
        Assert.Empty(_otp.Sent);
    }

    // --- UC-010 R2 : suppression par Google ---

    [Fact]
    public async Task UC010_R2_a_google_account_confirms_by_signing_in_again_with_the_same_google_account()
    {
        var (account, access) = await AGoogleAccount("google-sub-1");

        var landing = await GoogleRoundTrip("delete", access);

        Assert.Equal("http://localhost:5173/auth?error=ACCOUNT_DELETED", landing.Location);
        Assert.Contains(landing.SetCookies, c => c.StartsWith("cvia_at=;", StringComparison.Ordinal));
        Assert.Equal("google", await Scalar<string>($"SELECT confirmed_by FROM user_deletions WHERE user_id = '{account}'"));
    }

    [Fact]
    public async Task UC010_R2_another_google_account_does_not_confirm_and_comes_back_to_the_profile()
    {
        var (_, access) = await AGoogleAccount("google-sub-1");
        _google.Identity = new GoogleIdentity("google-sub-2", "other@gmail.com", EmailIsVerified: true);

        var landing = await GoogleRoundTrip("delete", access);

        Assert.Equal("http://localhost:5173/app/profile?error=GOOGLE_ACCOUNT_MISMATCH", landing.Location);
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM user_deletions"));
    }

    [Fact]
    public async Task A_link_or_delete_start_without_a_session_is_sent_back_to_sign_in()
    {
        var start = await Get("/api/v1/auth/google/start?intent=delete", cookie: null);

        Assert.Equal("http://localhost:5173/auth?error=SIGN_IN_REQUIRED", start.Location);
        Assert.DoesNotContain(start.SetCookies, c => c.StartsWith("cvia_google=", StringComparison.Ordinal));
    }

    // --- UC-011 : effacement ---

    [Fact]
    public async Task UC011_thirty_days_later_the_task_erases_the_account_and_all_it_owns()
    {
        var session = await SignInWithNumber();
        await _factory.Services.GetRequiredService<OutboxProcessor>().ProcessBatch(TestContext.Current.CancellationToken);
        await DeleteBySms(session);
        Assert.True(await Scalar<int>($"SELECT count(*)::int FROM credit_entries WHERE user_id = '{session.UserId}'") > 0);

        _time.Advance(TimeSpan.FromDays(30) - TimeSpan.FromMinutes(1));
        Assert.Equal(0, await Purge());

        _time.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(1, await Purge());

        foreach (var table in new[] { "users", "user_deletions", "sessions", "credit_entries", "credit_balances", "user_registrations" })
        {
            var column = table == "users" ? "id" : "user_id";
            Assert.Equal(0, await Scalar<int>($"SELECT count(*)::int FROM {table} WHERE {column} = '{session.UserId}'"));
        }

        Assert.Equal(0, await Purge());
    }

    [Fact]
    public async Task UC011_R3_the_number_can_open_a_new_account_after_the_erasure()
    {
        var session = await SignInWithNumber();
        await DeleteBySms(session);
        _time.Advance(TimeSpan.FromDays(30));
        await Purge();

        var again = await SignInWithNumber();

        Assert.NotEqual(session.UserId, again.UserId);
    }

    // --- UC-013 : lier Google ---

    [Fact]
    public async Task UC013_an_account_with_a_number_links_google_and_can_then_sign_in_with_it()
    {
        var session = await SignInWithNumber();

        var landing = await GoogleRoundTrip("link", session.Access);

        Assert.Equal("http://localhost:5173/app/profile?google=linked", landing.Location);
        var profile = await Send(HttpMethod.Get, "/api/v1/me", session.Cookies, json: null);
        using var body = JsonDocument.Parse(profile.Body);
        Assert.True(body.RootElement.GetProperty("hasGoogleSignIn").GetBoolean());
    }

    [Fact]
    public async Task UC013_a_google_account_already_used_by_another_account_is_refused()
    {
        await AGoogleAccount("google-sub-1");
        var session = await SignInWithNumber();

        var landing = await GoogleRoundTrip("link", session.Access);

        Assert.StartsWith("http://localhost:5173/app/profile?error=", landing.Location, StringComparison.Ordinal);
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM user_google_identities"));
    }

    // --- UC-007b : changer de pays ---

    [Fact]
    public async Task UC007b_an_open_country_is_taken_and_a_second_change_waits_thirty_days()
    {
        await Execute("UPDATE countries SET is_active = true WHERE code = 'SN'");
        var session = await SignInWithNumber();

        var changed = await Send(HttpMethod.Put, "/api/v1/me/country", session.Cookies, """{"countryCode":"SN"}""");

        Assert.Equal(HttpStatusCode.NoContent, changed.Status);
        Assert.Equal("SN", await Scalar<string>($"SELECT country_code FROM users WHERE id = '{session.UserId}'"));
        Assert.Equal(E164, await Scalar<string>($"SELECT phone_number FROM users WHERE id = '{session.UserId}'"));

        var tooSoon = await Send(HttpMethod.Put, "/api/v1/me/country", session.Cookies, """{"countryCode":"CM"}""");
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "COUNTRY_CHANGE_TOO_SOON"), (tooSoon.Status, tooSoon.Code));
    }

    [Fact]
    public async Task UC007b_R1_a_closed_country_is_refused()
    {
        var session = await SignInWithNumber();

        var changed = await Send(HttpMethod.Put, "/api/v1/me/country", session.Cookies, """{"countryCode":"GH"}""");

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "COUNTRY_NOT_AVAILABLE"), (changed.Status, changed.Code));
    }

    [Fact]
    public async Task UC007b_R3_a_pending_payment_blocks_the_change()
    {
        await Execute("UPDATE countries SET is_active = true WHERE code = 'SN'");
        var session = await SignInWithNumber();
        var paymentId = Guid.CreateVersion7();
        var pack = await Scalar<Guid>("SELECT id FROM credit_packs WHERE country_code = 'CM' LIMIT 1");
        await Execute($"""
            INSERT INTO payments (id, user_id, pack_id, credits, amount_minor, currency, version)
            VALUES ('{paymentId}', '{session.UserId}', '{pack}', 30, 2500, 'XAF', 0);
            INSERT INTO payment_states (id, user_id, payment_id, step, requested_at)
            VALUES ('{Guid.CreateVersion7()}', '{session.UserId}', '{paymentId}', 'paid', '{_time.GetUtcNow():O}');
            """);

        var changed = await Send(HttpMethod.Put, "/api/v1/me/country", session.Cookies, """{"countryCode":"SN"}""");

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PAYMENT_PENDING"), (changed.Status, changed.Code));
    }

    // --- Mise en place ---

    private sealed record Session(Guid UserId, string Access, string Refresh, string Device)
    {
        public string Cookies => $"cvia_at={Access}; {Device}";
    }

    private async Task<Session> SignInWithNumber()
    {
        var answer = await SignInAnswer();
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        using var body = JsonDocument.Parse(answer.Body);
        return new Session(
            body.RootElement.GetProperty("userId").GetGuid(),
            CookieValue(answer, "cvia_at="),
            CookieValue(answer, "cvia_rt="),
            _lastDevice!);
    }

    private string? _lastDevice;

    private async Task<Answer> SignInAnswer()
    {
        var requested = await Send(HttpMethod.Post, "/api/v1/auth/otp/request", cookie: null, SignInRequestBody());
        Assert.Equal(HttpStatusCode.OK, requested.Status);
        _lastDevice = $"cvia_device={CookieValue(requested, "cvia_device=")}";
        return await Send(
            HttpMethod.Post, "/api/v1/auth/otp/verify", _lastDevice, $$"""{"phoneNumber":"{{E164}}","code":"{{_otp.Sent[^1].Code}}"}""");
    }

    private async Task DeleteBySms(Session session)
    {
        _time.Advance(TimeSpan.FromMinutes(2));
        var requested = await Send(HttpMethod.Post, "/api/v1/me/deletion/code", session.Cookies, """{"channel":"whatsapp"}""");
        Assert.Equal(HttpStatusCode.OK, requested.Status);
        var deleted = await Send(HttpMethod.Post, "/api/v1/me/deletion", session.Cookies, $$"""{"code":"{{_otp.Sent[^1].Code}}"}""");
        Assert.Equal(HttpStatusCode.OK, deleted.Status);
    }

    /// <summary>Un compte né d'une connexion Google (UC-004), sans numéro.</summary>
    private async Task<(Guid Account, string Access)> AGoogleAccount(string googleSub)
    {
        _google.Identity = new GoogleIdentity(googleSub, $"{googleSub}@gmail.com", EmailIsVerified: true);
        var start = await Get("/api/v1/auth/google/start?country=CM&language=fr&termsVersion=" + CvIaApiFactory.TermsVersion, cookie: null);
        var state = System.Web.HttpUtility.ParseQueryString(new Uri(start.Location!).Query)["state"]!;
        var landing = await Get(
            $"/api/v1/auth/google/callback?code=fake&state={Uri.EscapeDataString(state)}", "cvia_google=" + CookieValue(start, "cvia_google="));
        var access = CookieValue(landing, "cvia_at=");
        var me = await Send(HttpMethod.Get, "/api/v1/me", $"cvia_at={access}", json: null);
        using var body = JsonDocument.Parse(me.Body);
        _google.Identity = new GoogleIdentity(googleSub, $"{googleSub}@gmail.com", EmailIsVerified: true);
        return (body.RootElement.GetProperty("id").GetGuid(), access);
    }

    private async Task<int> Purge()
    {
        using var scope = _factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AccountPurger>().RunOnce(TestContext.Current.CancellationToken);
    }

    private async Task<Answer> GoogleRoundTrip(string intent, string access)
    {
        var start = await Get($"/api/v1/auth/google/start?intent={intent}", $"cvia_at={access}");
        Assert.Equal(HttpStatusCode.Found, start.Status);
        var state = System.Web.HttpUtility.ParseQueryString(new Uri(start.Location!).Query)["state"]!;
        var cookie = "cvia_google=" + CookieValue(start, "cvia_google=");
        return await Get($"/api/v1/auth/google/callback?code=fake&state={Uri.EscapeDataString(state)}", $"{cookie}; cvia_at={access}");
    }

    private static string SignInRequestBody() =>
        $$"""{"countryCode":"CM","nationalNumber":"{{Number}}","channel":"whatsapp","uiLanguage":"fr","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""";

    private static string CookieValue(Answer answer, string name)
    {
        var setCookie = Assert.Single(answer.SetCookies, c => c.StartsWith(name, StringComparison.Ordinal));
        return setCookie.Split(';')[0][name.Length..];
    }

    private async Task<Answer> Get(string url, string? cookie)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        return await Read(await client.SendAsync(request, TestContext.Current.CancellationToken));
    }

    private async Task<Answer> Send(HttpMethod method, string url, string? cookie, string? json)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(method, url);
        if (json is not null)
        {
            request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        }

        request.Headers.Add("X-CvIa-Request", "1");
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        return await Read(await client.SendAsync(request, TestContext.Current.CancellationToken));
    }

    private static async Task<Answer> Read(HttpResponseMessage response)
    {
        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            string? code = null;
            if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
            {
                using var problem = JsonDocument.Parse(body);
                code = problem.RootElement.TryGetProperty("code", out var c) ? c.GetString() : null;
            }

            var cookies = response.Headers.TryGetValues("Set-Cookie", out var values) ? values.ToList() : [];
            return new Answer(response.StatusCode, body, code, response.Headers.Location?.ToString(), cookies);
        }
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

    private sealed record Answer(HttpStatusCode Status, string Body, string? Code, string? Location, List<string> SetCookies);
}