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

/// <summary>UC-007a en E2E : changer la langue du compte connecté, avec les vrais cookies et la vraie base.</summary>
public sealed class ChangeUiLanguageTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Url = "/api/v1/me/ui-language";

    private static readonly string[] Languages = ["en", "fr"];

    private readonly RecordingOtpSender _sender = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero));
    private readonly ConcurrentWrite _concurrentWrite = new();
    private string _connectionString = null!;
    private CvIaApiFactory _factory = null!;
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
            var original = services.Single(d => d.ServiceType == typeof(IUserRepository));
            services.Remove(original);
            services.AddScoped<IUserRepository>(provider => new ConcurrentWriteUsers(
                (IUserRepository)ActivatorUtilities.CreateInstance(provider, original.ImplementationType!), _concurrentWrite));
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task S4_R5_choosing_english_answers_204_without_body_and_the_profile_then_says_en()
    {
        var session = await SignIn();

        var answer = await Put(session.Access, """{"uiLanguage":"en"}""");

        Assert.Equal(HttpStatusCode.NoContent, answer.Status);
        Assert.Equal("", answer.Body);
        Assert.Equal("en", await ProfileLanguage(session.Access));
        Assert.Equal("en", await Scalar<string>("SELECT ui_language FROM users"));
        Assert.Equal(1, await Scalar<int>("SELECT version FROM users"));
    }

    [Fact]
    public async Task S3_R3_choosing_the_active_language_answers_204_and_writes_nothing()
    {
        var session = await SignIn();

        var answer = await Put(session.Access, """{"uiLanguage":"fr"}""");

        Assert.Equal(HttpStatusCode.NoContent, answer.Status);
        Assert.Equal("fr", await ProfileLanguage(session.Access));
        Assert.Equal(0, await Scalar<int>("SELECT version FROM users"));
    }

    [Theory]
    [InlineData("""{"uiLanguage":"pt"}""")]
    [InlineData("""{"uiLanguage":"EN"}""")]
    [InlineData("""{"uiLanguage":""}""")]
    [InlineData("""{}""")]
    [InlineData("""{"uiLanguage":"en","userId":"0193d5a0-0000-7000-8000-000000000001"}""")]
    public async Task S2_R2_an_unsupported_language_a_missing_one_or_an_unknown_member_is_a_400_and_the_account_is_unchanged(string body)
    {
        var session = await SignIn();

        var answer = await Put(session.Access, body);

        Assert.Equal(HttpStatusCode.BadRequest, answer.Status);
        Assert.Equal("fr", await ProfileLanguage(session.Access));
        Assert.Equal(0, await Scalar<int>("SELECT version FROM users"));
    }

    [Fact]
    public async Task S1_R1_without_a_token_it_is_a_401_and_the_account_is_unchanged()
    {
        await SignIn();

        var answer = await Put(access: null, """{"uiLanguage":"en"}""");

        Assert.Equal(HttpStatusCode.Unauthorized, answer.Status);
        Assert.Equal("fr", await Scalar<string>("SELECT ui_language FROM users"));
    }

    [Fact]
    public async Task R1_an_expired_token_is_a_401()
    {
        await SignIn();
        var expired = CvIaApiFactory.CreateToken(Guid.CreateVersion7(), TimeSpan.FromMinutes(-10), now: _time.GetUtcNow());

        Assert.Equal(HttpStatusCode.Unauthorized, (await Put(expired, """{"uiLanguage":"en"}""")).Status);
    }

    [Fact]
    public async Task Without_the_CSRF_header_it_is_a_403_and_the_account_is_unchanged()
    {
        var session = await SignIn();

        var answer = await Put(session.Access, """{"uiLanguage":"en"}""", csrf: false);

        Assert.Equal((HttpStatusCode.Forbidden, "CSRF_HEADER_MISSING"), (answer.Status, answer.Code));
        Assert.Equal("fr", await Scalar<string>("SELECT ui_language FROM users"));
    }

    [Fact]
    public async Task R1_the_token_of_an_account_that_no_longer_exists_is_a_401_since_UC010()
    {
        var token = CvIaApiFactory.CreateToken(Guid.CreateVersion7(), TimeSpan.FromHours(5), now: _time.GetUtcNow());

        var answer = await Put(token, """{"uiLanguage":"en"}""");

        Assert.Equal(HttpStatusCode.Unauthorized, answer.Status);
    }

    [Fact]
    public async Task R5_the_next_sign_in_on_another_phone_gets_the_language_of_the_account()
    {
        var session = await SignIn();
        await Put(session.Access, """{"uiLanguage":"en"}""");

        var next = await SignInAgain(session.Number, uiLanguage: "fr");

        Assert.Equal("en", next);
    }

    [Fact]
    public async Task R8_the_last_request_received_wins()
    {
        var session = await SignIn();

        await Put(session.Access, """{"uiLanguage":"en"}""");
        await Put(session.Access, """{"uiLanguage":"fr"}""");

        Assert.Equal("fr", await ProfileLanguage(session.Access));
        Assert.Equal(2, await Scalar<int>("SELECT version FROM users"));
    }

    [Fact]
    public async Task R8_two_simultaneous_requests_both_answer_204_and_one_of_the_two_languages_wins()
    {
        var session = await SignIn();

        var answers = await Task.WhenAll(Put(session.Access, """{"uiLanguage":"en"}"""), Put(session.Access, """{"uiLanguage":"fr"}"""));

        Assert.All(answers, a => Assert.Equal(HttpStatusCode.NoContent, a.Status));
        Assert.Contains(await ProfileLanguage(session.Access), Languages);
    }

    [Fact]
    public async Task R8_a_write_on_the_account_between_the_read_and_the_save_is_replayed_once_and_the_language_is_still_written()
    {
        var session = await SignIn();
        _concurrentWrite.Run = () => Execute("UPDATE users SET version = version + 1");

        var answer = await Put(session.Access, """{"uiLanguage":"en"}""");

        Assert.Equal(HttpStatusCode.NoContent, answer.Status);
        Assert.Equal("en", await Scalar<string>("SELECT ui_language FROM users"));
        Assert.Equal(2, await Scalar<int>("SELECT version FROM users"));
    }

    [Fact]
    public async Task R8_two_conflicts_in_a_row_are_a_409_CONCURRENCY_CONFLICT_and_the_language_is_unchanged()
    {
        var session = await SignIn();
        _concurrentWrite.Always = () => Execute("UPDATE users SET version = version + 1");

        var answer = await Put(session.Access, """{"uiLanguage":"en"}""");

        Assert.Equal((HttpStatusCode.Conflict, "CONCURRENCY_CONFLICT"), (answer.Status, answer.Code));
        Assert.Equal("fr", await Scalar<string>("SELECT ui_language FROM users"));
    }

    [Fact]
    public async Task R11_the_session_stays_renewable_after_the_change()
    {
        var session = await SignIn();

        await Put(session.Access, """{"uiLanguage":"en"}""");
        var renewal = await Send(HttpMethod.Post, "/api/v1/auth/session/refresh", $"cvia_rt={session.Refresh}", csrf: true, json: null);

        Assert.Equal(HttpStatusCode.OK, renewal.Status);
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM session_states WHERE step <> 'opened' AND step <> 'renewed'"));
    }

    // --- Mise en place ---

    private async Task<(string Access, string Refresh, string Number)> SignIn()
    {
        var number = $"6{++_numbers:D8}";
        var (device, _) = await RequestCode(number, "fr");
        var answer = await Send(
            HttpMethod.Post, "/api/v1/auth/otp/verify", device, csrf: true,
            $$"""{"phoneNumber":"+237{{number}}","code":"{{_sender.Sent[^1].Code}}"}""");
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        return (
            CookieValue(answer, "cvia_at="),
            CookieValue(answer, "cvia_rt="),
            number);
    }

    private async Task<string> SignInAgain(string number, string uiLanguage)
    {
        _time.Advance(TimeSpan.FromMinutes(10));
        var (device, _) = await RequestCode(number, uiLanguage);
        var answer = await Send(
            HttpMethod.Post, "/api/v1/auth/otp/verify", device, csrf: true,
            $$"""{"phoneNumber":"+237{{number}}","code":"{{_sender.Sent[^1].Code}}"}""");
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        using var body = JsonDocument.Parse(answer.Body);
        return body.RootElement.GetProperty("uiLanguage").GetString()!;
    }

    private async Task<(string Device, Answer Answer)> RequestCode(string number, string uiLanguage)
    {
        var body = $$"""{"countryCode":"CM","nationalNumber":"{{number}}","channel":"whatsapp","uiLanguage":"{{uiLanguage}}","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""";
        var answer = await Send(HttpMethod.Post, "/api/v1/auth/otp/request", cookie: null, csrf: true, body);
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        return ("cvia_device=" + CookieValue(answer, "cvia_device="), answer);
    }

    private static string CookieValue(Answer answer, string name)
    {
        var setCookie = Assert.Single(answer.SetCookies, c => c.StartsWith(name, StringComparison.Ordinal));
        return setCookie.Split(';')[0][name.Length..];
    }

    private Task<Answer> Put(string? access, string json, bool csrf = true) =>
        Send(HttpMethod.Put, Url, access is null ? null : $"cvia_at={access}", csrf, json);

    private async Task<string> ProfileLanguage(string access)
    {
        var answer = await Send(HttpMethod.Get, "/api/v1/me", $"cvia_at={access}", csrf: false, json: null);
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        using var body = JsonDocument.Parse(answer.Body);
        return body.RootElement.GetProperty("uiLanguage").GetString()!;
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

    /// <summary>Une écriture concurrente armée par le test : <c>Run</c> passe une seule fois, <c>Always</c> à chaque lecture du compte.</summary>
    private sealed class ConcurrentWrite
    {
        public Func<Task>? Run { get; set; }

        public Func<Task>? Always { get; set; }
    }

    private sealed class ConcurrentWriteUsers(IUserRepository inner, ConcurrentWrite concurrent) : IUserRepository
    {
        public async Task<User> Get(Guid userId, CancellationToken cancellationToken)
        {
            var user = await inner.Get(userId, cancellationToken);
            if (concurrent.Always is { } always)
            {
                await always();
            }
            else if (concurrent.Run is { } run)
            {
                concurrent.Run = null;
                await run();
            }

            return user;
        }

        public Task<User> GetByEmailConfirmation(byte[] tokenHash, CancellationToken cancellationToken) => inner.GetByEmailConfirmation(tokenHash, cancellationToken);

        public Task<User?> FindByPhone(PhoneNumber phoneNumber, CancellationToken cancellationToken) => inner.FindByPhone(phoneNumber, cancellationToken);

        public Task<User?> FindByGoogleId(string googleId, CancellationToken cancellationToken) => inner.FindByGoogleId(googleId, cancellationToken);

        public Task<bool> EmailIsTaken(string normalizedEmail, CancellationToken cancellationToken) => inner.EmailIsTaken(normalizedEmail, cancellationToken);

        public Task<User?> Find(Guid userId, CancellationToken cancellationToken) => inner.Find(userId, cancellationToken);

        public Task Save(User user, CancellationToken cancellationToken) => inner.Save(user, cancellationToken);

        public Task Remove(User user, CancellationToken cancellationToken) => inner.Remove(user, cancellationToken);
    }
}