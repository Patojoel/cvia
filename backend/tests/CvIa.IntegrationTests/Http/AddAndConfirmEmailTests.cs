using System.Net;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-008 et UC-009 en E2E : ajouter un e-mail, ouvrir le lien, avec les vrais cookies et la vraie base.</summary>
public sealed class AddAndConfirmEmailTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string AddUrl = "/api/v1/me/email";
    private const string ConfirmUrl = "/api/v1/auth/email/confirm";

    private readonly RecordingOtpSender _otp = new();
    private readonly RecordingEmailSender _mails = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero));
    private string _connectionString = null!;
    private CvIaApiFactory _factory = null!;
    private int _numbers;

    public async ValueTask InitializeAsync()
    {
        _connectionString = await postgres.CreateMigratedDatabase();
        _factory = new CvIaApiFactory(_connectionString, configureServices: services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_otp);
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(_mails);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_time);
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    // --- UC-008 ---

    [Fact]
    public async Task A1_A2_A5_adding_an_address_answers_204_keeps_it_lowercase_unverified_and_sends_the_link_built_from_the_frontend_url()
    {
        var session = await SignIn();

        var answer = await Add(session.Access, """{"email":"Awa@Mail.CM"}""");

        Assert.Equal(HttpStatusCode.NoContent, answer.Status);
        Assert.Equal("", answer.Body);
        Assert.Equal("awa@mail.cm", await Scalar<string>("SELECT email FROM user_emails"));
        Assert.Equal(DBNull.Value, await Scalar<object>("SELECT verified_at FROM user_emails"));
        var mail = Assert.Single(_mails.Sent);
        Assert.Equal("awa@mail.cm", mail.Address);
        Assert.StartsWith($"{CvIaApiFactory.FrontendBaseUrl}/email/confirm?token=", mail.Link, StringComparison.Ordinal);
        var profile = await Profile(session.Access);
        Assert.Equal("awa@mail.cm", profile.GetProperty("email").GetString());
        Assert.False(profile.GetProperty("emailVerified").GetBoolean());
    }

    [Fact]
    public async Task The_database_keeps_only_the_hash_of_the_token_with_a_24_hour_expiry()
    {
        var session = await SignIn();

        await Add(session.Access, """{"email":"awa@mail.cm"}""");

        Assert.Equal(32, await Scalar<int>("SELECT length(token_hash) FROM user_email_confirmations"));
        Assert.Equal(
            TimeSpan.FromHours(24),
            await Scalar<DateTime>("SELECT expires_at FROM user_email_confirmations") - await Scalar<DateTime>("SELECT sent_at FROM user_email_confirmations"));
    }

    [Theory]
    [InlineData("""{"email":"awa@"}""")]
    [InlineData("""{"email":""}""")]
    [InlineData("""{}""")]
    [InlineData("""{"email":"awa@mail.cm","userId":"0193d5a0-0000-7000-8000-000000000001"}""")]
    public async Task A2_a_malformed_body_is_a_400_and_nothing_is_sent(string body)
    {
        var session = await SignIn();

        var answer = await Add(session.Access, body);

        Assert.Equal(HttpStatusCode.BadRequest, answer.Status);
        Assert.Empty(_mails.Sent);
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM user_emails"));
    }

    [Fact]
    public async Task A2_an_address_of_255_characters_is_a_400()
    {
        var session = await SignIn();
        var tooLong = new string('a', 250) + "@m.cm";

        Assert.Equal(HttpStatusCode.BadRequest, (await Add(session.Access, $$"""{"email":"{{tooLong}}"}""")).Status);
    }

    [Fact]
    public async Task A1_without_a_token_it_is_a_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Add(access: null, """{"email":"awa@mail.cm"}""")).Status);
    }

    [Fact]
    public async Task Without_the_CSRF_header_it_is_a_403_and_nothing_is_sent()
    {
        var session = await SignIn();

        var answer = await Add(session.Access, """{"email":"awa@mail.cm"}""", csrf: false);

        Assert.Equal((HttpStatusCode.Forbidden, "CSRF_HEADER_MISSING"), (answer.Status, answer.Code));
        Assert.Empty(_mails.Sent);
    }

    [Fact]
    public async Task A1_the_token_of_an_account_that_no_longer_exists_is_a_404_USER_NOT_FOUND()
    {
        var token = CvIaApiFactory.CreateToken(Guid.CreateVersion7(), TimeSpan.FromHours(5), now: _time.GetUtcNow());

        var answer = await Add(token, """{"email":"awa@mail.cm"}""");

        Assert.Equal((HttpStatusCode.NotFound, "USER_NOT_FOUND"), (answer.Status, answer.Code));
    }

    [Fact]
    public async Task A3_an_account_with_a_verified_email_is_a_422_EMAIL_ALREADY_VERIFIED()
    {
        var session = await SignIn();
        await Execute("INSERT INTO user_emails (user_id, email, verified_at) SELECT id, 'old@mail.cm', now() FROM users");

        var answer = await Add(session.Access, """{"email":"awa@mail.cm"}""");

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "EMAIL_ALREADY_VERIFIED"), (answer.Status, answer.Code));
        Assert.Empty(_mails.Sent);
        Assert.Equal("old@mail.cm", await Scalar<string>("SELECT email FROM user_emails"));
    }

    [Fact]
    public async Task A4_an_address_verified_on_another_account_is_a_422_EMAIL_TAKEN_and_nothing_is_sent_or_kept()
    {
        var session = await SignIn();
        await SeedOtherAccount(verified: true);

        var answer = await Add(session.Access, """{"email":"Awa@Mail.cm"}""");

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "EMAIL_TAKEN"), (answer.Status, answer.Code));
        Assert.Empty(_mails.Sent);
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM user_emails"));
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM user_email_confirmations"));
    }

    [Fact]
    public async Task A4_an_address_only_pending_on_another_account_does_not_block()
    {
        var session = await SignIn();
        await SeedOtherAccount(verified: false);

        var answer = await Add(session.Access, """{"email":"awa@mail.cm"}""");

        Assert.Equal(HttpStatusCode.NoContent, answer.Status);
        Assert.Equal(2, await Scalar<int>("SELECT count(*)::int FROM user_emails WHERE email = 'awa@mail.cm'"));
    }

    [Fact]
    public async Task A5_the_old_link_stops_working_when_another_address_is_added_and_the_new_one_works()
    {
        var session = await SignIn();
        await Add(session.Access, """{"email":"awa@mail.cm"}""");
        var oldToken = _mails.LastToken;
        await Add(session.Access, """{"email":"awa@gmail.com"}""");
        var newToken = _mails.LastToken;

        var old = await Confirm(oldToken);
        var fresh = await Confirm(newToken);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "EMAIL_LINK_INVALID"), (old.Status, old.Code));
        Assert.Equal(HttpStatusCode.NoContent, fresh.Status);
        Assert.Equal(("awa@gmail.com", 1), (await Scalar<string>("SELECT email FROM user_emails"), await Scalar<int>("SELECT count(*)::int FROM user_emails WHERE verified_at IS NOT NULL")));
    }

    [Fact]
    public async Task A6_the_fourth_addition_within_an_hour_is_a_429_with_a_retry_delay_and_sends_nothing_more()
    {
        var session = await SignIn();
        for (var i = 1; i <= 3; i++)
        {
            Assert.Equal(HttpStatusCode.NoContent, (await Add(session.Access, $$"""{"email":"awa{{i}}@mail.cm"}""")).Status);
        }

        var answer = await Add(session.Access, """{"email":"awa4@mail.cm"}""");

        Assert.Equal((HttpStatusCode.TooManyRequests, "TOO_MANY_REQUESTS"), (answer.Status, answer.Code));
        Assert.Equal(3600, answer.RetryAfterSeconds);
        Assert.Equal(3, _mails.Sent.Count);
    }

    [Fact]
    public async Task A6_the_limit_is_per_account_another_account_still_sends()
    {
        var first = await SignIn();
        var second = await SignIn();
        for (var i = 1; i <= 4; i++)
        {
            await Add(first.Access, $$"""{"email":"awa{{i}}@mail.cm"}""");
        }

        var answer = await Add(second.Access, """{"email":"other@mail.cm"}""");

        Assert.Equal(HttpStatusCode.NoContent, answer.Status);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public async Task A7_the_mail_follows_the_language_of_the_account_not_the_one_of_the_request(string language)
    {
        var session = await SignIn();
        await Execute($"UPDATE users SET ui_language = '{language}'");

        await Add(session.Access, """{"email":"awa@mail.cm"}""", acceptLanguage: language == "en" ? "fr" : "en");

        Assert.Equal(language, Assert.Single(_mails.Sent).Language.Code());
    }

    [Fact]
    public async Task A_delivery_failure_is_a_503_EMAIL_DELIVERY_FAILED_and_nothing_is_kept()
    {
        var session = await SignIn();
        _mails.FailWith = new EmailDeliveryFailed();

        var answer = await Add(session.Access, """{"email":"awa@mail.cm"}""");

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "EMAIL_DELIVERY_FAILED"), (answer.Status, answer.Code));
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM user_emails"));
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM user_email_confirmations"));
    }

    // --- UC-009 ---

    [Fact]
    public async Task C1_C4_the_link_works_without_any_cookie_and_the_profile_then_says_verified()
    {
        var session = await SignIn();
        await Add(session.Access, """{"email":"awa@mail.cm"}""");

        var answer = await Confirm(_mails.LastToken);

        Assert.Equal(HttpStatusCode.NoContent, answer.Status);
        Assert.Equal("", answer.Body);
        var profile = await Profile(session.Access);
        Assert.Equal("awa@mail.cm", profile.GetProperty("email").GetString());
        Assert.True(profile.GetProperty("emailVerified").GetBoolean());
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM user_email_confirmations"));
    }

    [Fact]
    public async Task C2_the_link_is_still_valid_one_second_before_24_hours()
    {
        var session = await SignIn();
        await Add(session.Access, """{"email":"awa@mail.cm"}""");
        _time.Advance(TimeSpan.FromHours(24) - TimeSpan.FromSeconds(1));

        Assert.Equal(HttpStatusCode.NoContent, (await Confirm(_mails.LastToken)).Status);
    }

    [Fact]
    public async Task C2_the_link_is_a_422_EMAIL_LINK_EXPIRED_one_second_after_24_hours_and_the_address_stays_unverified()
    {
        var session = await SignIn();
        await Add(session.Access, """{"email":"awa@mail.cm"}""");
        _time.Advance(TimeSpan.FromHours(24) + TimeSpan.FromSeconds(1));

        var answer = await Confirm(_mails.LastToken);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "EMAIL_LINK_EXPIRED"), (answer.Status, answer.Code));
        Assert.Equal(DBNull.Value, await Scalar<object>("SELECT verified_at FROM user_emails"));
    }

    [Fact]
    public async Task C2_a_link_used_twice_is_a_422_EMAIL_LINK_INVALID_the_second_time()
    {
        var session = await SignIn();
        await Add(session.Access, """{"email":"awa@mail.cm"}""");
        var token = _mails.LastToken;
        await Confirm(token);

        var second = await Confirm(token);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "EMAIL_LINK_INVALID"), (second.Status, second.Code));
    }

    [Fact]
    public async Task C2_an_unknown_token_is_a_422_EMAIL_LINK_INVALID()
    {
        Assert.Equal(
            (HttpStatusCode.UnprocessableEntity, "EMAIL_LINK_INVALID"),
            await Confirm("unknown-token") is { } answer ? (answer.Status, answer.Code) : default);
    }

    [Fact]
    public async Task C3_an_address_verified_on_another_account_in_the_meantime_is_a_422_EMAIL_TAKEN_and_stays_unverified()
    {
        var session = await SignIn();
        await Add(session.Access, """{"email":"awa@mail.cm"}""");
        await SeedOtherAccount(verified: true);

        var answer = await Confirm(_mails.LastToken);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "EMAIL_TAKEN"), (answer.Status, answer.Code));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM user_emails WHERE verified_at IS NULL"));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM user_email_confirmations"));
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"token":""}""")]
    [InlineData("""{"token":"a","extra":1}""")]
    public async Task A_malformed_confirmation_body_is_a_400(string body)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, ConfirmUrl, cookie: null, csrf: true, body)).Status);
    }

    [Fact]
    public async Task Confirming_without_the_CSRF_header_is_a_403()
    {
        var session = await SignIn();
        await Add(session.Access, """{"email":"awa@mail.cm"}""");

        var answer = await Send(HttpMethod.Post, ConfirmUrl, cookie: null, csrf: false, $$"""{"token":"{{_mails.LastToken}}"}""");

        Assert.Equal((HttpStatusCode.Forbidden, "CSRF_HEADER_MISSING"), (answer.Status, answer.Code));
        Assert.Equal(DBNull.Value, await Scalar<object>("SELECT verified_at FROM user_emails"));
    }

    // --- Mise en place ---

    private Task<Answer> Add(string? access, string json, bool csrf = true, string? acceptLanguage = null) =>
        Send(HttpMethod.Put, AddUrl, access is null ? null : $"cvia_at={access}", csrf, json, acceptLanguage);

    private Task<Answer> Confirm(string token) =>
        Send(HttpMethod.Post, ConfirmUrl, cookie: null, csrf: true, $$"""{"token":"{{token}}"}""");

    private async Task<JsonElement> Profile(string access)
    {
        var answer = await Send(HttpMethod.Get, "/api/v1/me", $"cvia_at={access}", csrf: false, json: null);
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        return JsonDocument.Parse(answer.Body).RootElement.Clone();
    }

    private async Task SeedOtherAccount(bool verified)
    {
        var id = Guid.CreateVersion7();
        await Execute($"INSERT INTO users (id, country_code, ui_language, phone_number, version) VALUES ('{id}', 'CM', 'fr', '+237699999999', 0)");
        await Execute($"INSERT INTO user_emails (user_id, email, verified_at) VALUES ('{id}', 'awa@mail.cm', {(verified ? "now()" : "NULL")})");
    }

    private async Task<(string Access, string Refresh)> SignIn()
    {
        var number = $"6{++_numbers:D8}";
        var body = $$"""{"countryCode":"CM","nationalNumber":"{{number}}","channel":"sms","uiLanguage":"fr","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""";
        var requested = await Send(HttpMethod.Post, "/api/v1/auth/otp/request", cookie: null, csrf: true, body);
        Assert.Equal(HttpStatusCode.OK, requested.Status);
        var device = "cvia_device=" + CookieValue(requested, "cvia_device=");
        var answer = await Send(
            HttpMethod.Post, "/api/v1/auth/otp/verify", device, csrf: true,
            $$"""{"phoneNumber":"+237{{number}}","code":"{{_otp.Sent[^1].Code}}"}""");
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        return (CookieValue(answer, "cvia_at="), CookieValue(answer, "cvia_rt="));
    }

    private static string CookieValue(Answer answer, string name)
    {
        var setCookie = Assert.Single(answer.SetCookies, c => c.StartsWith(name, StringComparison.Ordinal));
        return setCookie.Split(';')[0][name.Length..];
    }

    private async Task<Answer> Send(HttpMethod method, string url, string? cookie, bool csrf, string? json, string? acceptLanguage = null)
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

        if (acceptLanguage is not null)
        {
            request.Headers.Add("Accept-Language", acceptLanguage);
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
        var retryAfter = response.Headers.RetryAfter?.Delta is { } delta ? (int)delta.TotalSeconds : (int?)null;
        return new Answer(response.StatusCode, body, code, cookies, retryAfter);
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

    private sealed record Answer(HttpStatusCode Status, string Body, string? Code, List<string> SetCookies, int? RetryAfterSeconds);
}