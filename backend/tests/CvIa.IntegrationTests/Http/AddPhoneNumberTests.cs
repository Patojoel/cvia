using System.Net;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-012 en E2E : un compte Google demande le code, ajoute son numéro, puis peut se connecter avec ce numéro.</summary>
public sealed class AddPhoneNumberTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string CodeUrl = "/api/v1/me/phone-number/code";
    private const string AddUrl = "/api/v1/me/phone-number";
    private const string Number = "612345678";
    private const string E164 = "+237612345678";

    private readonly RecordingOtpSender _otp = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero));
    private string _connectionString = null!;
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        _connectionString = await postgres.CreateMigratedDatabase();
        _factory = new CvIaApiFactory(_connectionString, configureServices: services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_otp);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_time);
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task S4_S10_S12_a_google_account_adds_its_number_then_signs_in_with_it_into_the_same_account()
    {
        var (account, access) = await AGoogleAccount(language: "en");

        var requested = await RequestCode(access, device: null);

        Assert.Equal(HttpStatusCode.OK, requested.Status);
        using (var body = JsonDocument.Parse(requested.Body))
        {
            Assert.Equal("whatsapp", body.RootElement.GetProperty("channel").GetString());
            Assert.Equal(60, body.RootElement.GetProperty("resendAfterSeconds").GetInt32());
        }

        var message = Assert.Single(_otp.Sent);
        Assert.Equal(E164, message.Phone.Value);
        Assert.Equal(UiLanguage.En, message.Language);
        var device = CookieValue(requested, "cvia_device=");

        var added = await Add(access, device, message.Code);

        Assert.Equal(HttpStatusCode.NoContent, added.Status);
        Assert.Equal(E164, (await Profile(access)).GetProperty("phoneNumber").GetString());
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM outbox_messages WHERE type = 'identity.phone_number_verified'"));
        Assert.Equal(account, await SignInWithNumber());
    }

    /// <summary>UC-021 R12 : l'écran sait combien de crédits attendent, sans nombre écrit en dur.</summary>
    [Fact]
    public async Task UC_021_R12_the_welcome_credits_wait_for_the_number_then_no_longer_wait()
    {
        await Execute("UPDATE billing_countries SET welcome_bonus_credits = 7 WHERE country_code = 'CM'");
        var (_, access) = await AGoogleAccount();

        Assert.Equal((0, 7), await Credits(access));

        var requested = await RequestCode(access, device: null);
        await Add(access, CookieValue(requested, "cvia_device="), _otp.Sent[^1].Code);

        Assert.Equal(0, (await Credits(access)).Pending);
    }

    /// <summary>UC-020 R1 : la promesse affichée n'est pas un droit. Un numéro déjà crédité n'apporte rien au nouveau compte.</summary>
    [Fact]
    public async Task UC_020_R1_a_number_already_credited_brings_nothing_to_a_new_google_account()
    {
        var first = await SignInWithNumber();
        await Relay();
        Assert.Equal(5, await Scalar<int>($"SELECT available FROM credit_balances WHERE user_id = '{first}'"));
        await Execute($"DELETE FROM users WHERE id = '{first}'");
        _time.Advance(TimeSpan.FromMinutes(2));
        var (_, access) = await AGoogleAccount();
        Assert.Equal((0, 5), await Credits(access));

        var requested = await RequestCode(access, device: null);
        var added = await Add(access, CookieValue(requested, "cvia_device="), _otp.Sent[^1].Code);
        await Relay();

        Assert.Equal(HttpStatusCode.NoContent, added.Status);
        Assert.Equal((0, 0), await Credits(access));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM welcome_bonus_grants"));
    }

    [Fact]
    public async Task S11_R12_the_same_entry_sent_again_is_still_a_204_and_announces_nothing_more()
    {
        var (_, access) = await AGoogleAccount();
        var requested = await RequestCode(access, device: null);
        var device = CookieValue(requested, "cvia_device=");
        await Add(access, device, _otp.Sent[^1].Code);

        var replay = await Add(access, device, _otp.Sent[^1].Code);

        Assert.Equal(HttpStatusCode.NoContent, replay.Status);
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM outbox_messages WHERE type = 'identity.phone_number_verified'"));
    }

    [Fact]
    public async Task S7_R6_a_sign_in_code_cannot_add_the_number()
    {
        var (_, access) = await AGoogleAccount();
        var signIn = await Send(HttpMethod.Post, "/api/v1/auth/otp/request", cookie: null, csrf: true, SignInRequestBody());
        var device = CookieValue(signIn, "cvia_device=");

        var added = await Add(access, device, _otp.Sent[^1].Code);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "OTP_EXPIRED"), (added.Status, added.Code));
        Assert.Equal(JsonValueKind.Null, (await Profile(access)).GetProperty("phoneNumber").ValueKind);
    }

    [Fact]
    public async Task R6_an_add_code_never_signs_in_and_creates_no_account()
    {
        var (_, access) = await AGoogleAccount();
        var requested = await RequestCode(access, device: null);
        var device = CookieValue(requested, "cvia_device=");

        var signIn = await Send(
            HttpMethod.Post, "/api/v1/auth/otp/verify", $"cvia_device={device}", csrf: true,
            $$"""{"phoneNumber":"{{E164}}","code":"{{_otp.Sent[^1].Code}}"}""");

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "OTP_EXPIRED"), (signIn.Status, signIn.Code));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM users"));
    }

    [Fact]
    public async Task S9_R7_a_number_of_another_account_is_a_422_PHONE_NUMBER_TAKEN_after_the_right_code()
    {
        await Execute($"INSERT INTO users (id, country_code, ui_language, phone_number, version) VALUES ('{Guid.CreateVersion7()}', 'CM', 'fr', '{E164}', 0)");
        var (account, access) = await AGoogleAccount();
        var requested = await RequestCode(access, device: null);

        var added = await Add(access, CookieValue(requested, "cvia_device="), _otp.Sent[^1].Code);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PHONE_NUMBER_TAKEN"), (added.Status, added.Code));
        Assert.Equal(DBNull.Value, await Scalar<object>($"SELECT phone_number FROM users WHERE id = '{account}'"));
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM outbox_messages WHERE type = 'identity.phone_number_verified'"));
    }

    [Fact]
    public async Task S1_R1_an_account_that_has_a_number_is_a_422_PHONE_NUMBER_ALREADY_SET_and_gets_no_code()
    {
        var account = Guid.CreateVersion7();
        await Execute($"INSERT INTO users (id, country_code, ui_language, phone_number, version) VALUES ('{account}', 'CM', 'fr', '+237699999999', 0)");

        var requested = await RequestCode(Token(account), device: null);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PHONE_NUMBER_ALREADY_SET"), (requested.Status, requested.Code));
        Assert.Empty(_otp.Sent);
    }

    [Fact]
    public async Task Without_a_token_both_routes_are_a_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await RequestCode(access: null, device: null)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Add(access: null, device: null, "123456")).Status);
    }

    [Fact]
    public async Task Without_the_CSRF_header_it_is_a_403_and_no_code_is_sent()
    {
        var (_, access) = await AGoogleAccount();

        var requested = await Send(HttpMethod.Post, CodeUrl, $"cvia_at={access}", csrf: false, AddRequestBody());

        Assert.Equal((HttpStatusCode.Forbidden, "CSRF_HEADER_MISSING"), (requested.Status, requested.Code));
        Assert.Empty(_otp.Sent);
    }

    // --- Mise en place ---

    private async Task<(Guid Account, string Access)> AGoogleAccount(string language = "fr")
    {
        var account = Guid.CreateVersion7();
        await Execute($"INSERT INTO users (id, country_code, ui_language, phone_number, version) VALUES ('{account}', 'CM', '{language}', NULL, 0)");
        return (account, Token(account));
    }

    private string Token(Guid account) => CvIaApiFactory.CreateToken(account, TimeSpan.FromHours(5), now: _time.GetUtcNow());

    private static string AddRequestBody() => $$"""{"countryCode":"CM","nationalNumber":"{{Number}}","channel":"whatsapp"}""";

    private static string SignInRequestBody() =>
        $$"""{"countryCode":"CM","nationalNumber":"{{Number}}","channel":"whatsapp","uiLanguage":"fr","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""";

    private Task<Answer> RequestCode(string? access, string? device) =>
        Send(HttpMethod.Post, CodeUrl, Cookies(access, device), csrf: true, AddRequestBody());

    private Task<Answer> Add(string? access, string? device, string code) =>
        Send(HttpMethod.Put, AddUrl, Cookies(access, device), csrf: true, $$"""{"phoneNumber":"{{E164}}","code":"{{code}}"}""");

    private static string? Cookies(string? access, string? device)
    {
        var parts = new[] { access is null ? null : $"cvia_at={access}", device is null ? null : $"cvia_device={device}" }.OfType<string>().ToList();
        return parts.Count == 0 ? null : string.Join("; ", parts);
    }

    private async Task<Guid> SignInWithNumber()
    {
        _time.Advance(TimeSpan.FromMinutes(2));
        var requested = await Send(HttpMethod.Post, "/api/v1/auth/otp/request", cookie: null, csrf: true, SignInRequestBody());
        Assert.Equal(HttpStatusCode.OK, requested.Status);
        var answer = await Send(
            HttpMethod.Post, "/api/v1/auth/otp/verify", $"cvia_device={CookieValue(requested, "cvia_device=")}", csrf: true,
            $$"""{"phoneNumber":"{{E164}}","code":"{{_otp.Sent[^1].Code}}"}""");
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        using var body = JsonDocument.Parse(answer.Body);
        return body.RootElement.GetProperty("userId").GetGuid();
    }

    private async Task<JsonElement> Profile(string access)
    {
        var answer = await Send(HttpMethod.Get, "/api/v1/me", $"cvia_at={access}", csrf: false, json: null);
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        return JsonDocument.Parse(answer.Body).RootElement.Clone();
    }

    /// <summary>Livre toutes les annonces en attente ; le relais de fond peut en prendre une au même moment.</summary>
    private async Task Relay()
    {
        const string Pending = "SELECT count(*)::int FROM outbox_messages WHERE processed_at IS NULL";
        for (var attempt = 0; attempt < 50 && await Scalar<int>(Pending) > 0; attempt++)
        {
            await _factory.Services.GetRequiredService<OutboxProcessor>().ProcessBatch(TestContext.Current.CancellationToken);
            await Task.Delay(TimeSpan.FromMilliseconds(100), TestContext.Current.CancellationToken);
        }

        Assert.Equal(0, await Scalar<int>(Pending));
    }

    private async Task<(int Balance, int Pending)> Credits(string access)
    {
        var answer = await Send(HttpMethod.Get, "/api/v1/me/credits", $"cvia_at={access}", csrf: false, json: null);
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        using var body = JsonDocument.Parse(answer.Body);
        return (body.RootElement.GetProperty("balance").GetInt32(), body.RootElement.GetProperty("pendingWelcomeBonus").GetInt32());
    }

    private static string CookieValue(Answer answer, string name)
    {
        var setCookie = Assert.Single(answer.SetCookies, c => c.StartsWith(name, StringComparison.Ordinal));
        return setCookie.Split(';')[0][name.Length..];
    }

    private async Task<Answer> Send(HttpMethod method, string url, string? cookie, bool csrf, string? json)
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
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            using var problem = JsonDocument.Parse(body);
            code = problem.RootElement.TryGetProperty("code", out var c) ? c.GetString() : null;
        }

        var cookies = response.Headers.TryGetValues("Set-Cookie", out var values) ? values.ToList() : [];
        return new Answer(response.StatusCode, body, code, cookies);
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

    private sealed record Answer(HttpStatusCode Status, string Body, string? Code, List<string> SetCookies);
}