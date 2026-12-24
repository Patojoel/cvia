using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using CvIa.Api.Admin;
using CvIa.Api.Shared.Operator;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// UC-070 à UC-072 en E2E. L'espace admin n'a pas encore de route à lui : une route témoin est ajoutée au groupe réel
/// (<c>MapAdminGroup</c>), qui porte la politique et la limite à prouver.
/// </summary>
public sealed class AdminAccessTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Probe = "/api/v1/admin/probe";
    private const string Number = "+237612345678";

    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");
    private static readonly Guid GoogleUserId = Guid.Parse("0193d5a0-0000-7000-8000-000000000002");

    private string _connectionString = null!;
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        _connectionString = await postgres.CreateMigratedDatabase();
        _factory = Factory(new Dictionary<string, string>());
        await Execute($"""
            INSERT INTO users (id, country_code, ui_language, phone_number, version)
            VALUES ('{UserId}', 'CM', 'fr', '{Number}', 0), ('{GoogleUserId}', 'CM', 'fr', NULL, 0)
            """);
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task UC072_R2_a_candidate_gets_the_same_answer_as_for_a_page_that_does_not_exist()
    {
        var admin = await Get(Probe, Token(UserId));
        var unknown = await Get("/api/v1/n-existe-pas", Token(UserId));

        Assert.Equal(HttpStatusCode.NotFound, admin.Status);
        Assert.Equal(unknown.Status, admin.Status);
        Assert.Equal(Shape(unknown.Body), Shape(admin.Body));
    }

    [Fact]
    public async Task UC072_S3_a_visitor_without_a_session_is_asked_to_sign_in()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Get(Probe, token: null)).Status);
    }

    [Fact]
    public async Task UC070_S1_the_account_opens_the_admin_space_with_the_same_token_right_after_the_grant()
    {
        var token = Token(UserId);
        Assert.Equal(HttpStatusCode.NotFound, (await Get(Probe, token)).Status);

        await Operate("admin", "grant-role", "--phone", Number);

        Assert.Equal(HttpStatusCode.OK, (await Get(Probe, token)).Status);
    }

    [Fact]
    public async Task UC071_S1_a_revoked_admin_is_refused_at_the_next_request_and_stays_a_candidate()
    {
        var token = Token(UserId);
        await Operate("admin", "grant-role", "--user", UserId.ToString());
        Assert.Equal(HttpStatusCode.OK, (await Get(Probe, token)).Status);

        await Operate("admin", "revoke-role", "--user", UserId.ToString());

        Assert.Equal(HttpStatusCode.NotFound, (await Get(Probe, token)).Status);
        Assert.Equal(HttpStatusCode.OK, (await Get("/api/v1/me/credits", token)).Status);
    }

    [Fact]
    public async Task UC071_S3_an_admin_who_asked_for_deletion_is_refused_at_once()
    {
        var token = Token(UserId);
        await Operate("admin", "grant-role", "--user", UserId.ToString());

        await Execute($"INSERT INTO user_deletions (user_id, requested_at, confirmed_by) VALUES ('{UserId}', now(), 'sms')");

        Assert.Equal(HttpStatusCode.Unauthorized, (await Get(Probe, token)).Status);
    }

    [Theory]
    [InlineData("cvia_admin")]
    [InlineData("role")]
    public async Task A_token_that_claims_to_be_admin_does_not_open_the_admin_space(string claim)
    {
        var forged = CvIaApiFactory.CreateToken(UserId, extraClaims: new Dictionary<string, object> { [claim] = claim == "role" ? "admin" : "true" });

        Assert.Equal(HttpStatusCode.NotFound, (await Get(Probe, forged)).Status);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UC072_R1_the_profile_says_whether_the_account_is_admin(bool granted)
    {
        if (granted)
        {
            await Operate("admin", "grant-role", "--user", UserId.ToString());
        }

        var me = await Get("/api/v1/me", Token(UserId));

        using var body = JsonDocument.Parse(me.Body);
        Assert.Equal(granted, body.RootElement.GetProperty("isAdmin").GetBoolean());
    }

    [Fact]
    public async Task The_admin_space_is_limited_per_admin()
    {
        await Operate("admin", "grant-role", "--user", UserId.ToString());
        await using var factory = Factory(new Dictionary<string, string> { ["RateLimiting:AdminRequestsPerUserPerMinute"] = "2" });
        using var client = factory.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++)
        {
            statuses.Add((await Get(client, Probe, Token(UserId))).Status);
        }

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], statuses);
    }

    [Theory]
    [InlineData("DELETE")]
    [InlineData("HEAD")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("OPTIONS")]
    [InlineData("PROPFIND")]
    public async Task UC072_RC1_no_method_tells_a_candidate_that_an_admin_route_exists(string method)
    {
        var existing = await Call(method, Probe, Token(UserId));
        var unknown = await Call(method, "/api/v1/admin/inconnue", Token(UserId));
        var nowhere = await Call(method, "/api/v1/n-existe-pas", Token(UserId));

        Assert.Equal(HttpStatusCode.NotFound, existing.Status);
        Assert.Equal((unknown.Status, unknown.Problem, unknown.Headers), (existing.Status, existing.Problem, existing.Headers));
        Assert.Equal((nowhere.Status, nowhere.Problem, nowhere.Headers), (existing.Status, existing.Problem, existing.Headers));
    }

    [Theory]
    [InlineData("DELETE", "/api/v1/admin/probe")]
    [InlineData("HEAD", "/api/v1/admin/inconnue")]
    [InlineData("GET", "/api/v1/admin/inconnue")]
    public async Task UC072_an_admin_is_told_that_nothing_answers_there(string method, string path)
    {
        await Operate("admin", "grant-role", "--user", UserId.ToString());

        Assert.Equal(HttpStatusCode.NotFound, (await Call(method, path, Token(UserId))).Status);
        Assert.Equal(HttpStatusCode.OK, (await Get(Probe, Token(UserId))).Status);
    }

    [Theory]
    [InlineData("DELETE")]
    [InlineData("HEAD")]
    public async Task UC072_S3_a_visitor_is_asked_to_sign_in_whatever_the_method(string method)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Call(method, Probe, token: null)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Call(method, "/api/v1/admin/inconnue", token: null)).Status);
    }

    // --- La commande d'exploitation ---

    [Fact]
    public async Task UC070_the_operator_reads_the_outcome_and_never_the_number()
    {
        Assert.Equal((0, "granted"), await Operate("admin", "grant-role", "--phone", Number));
        Assert.Equal((0, "already_admin"), await Operate("admin", "grant-role", "--phone", Number));
        Assert.Equal((0, "revoked"), await Operate("admin", "revoke-role", "--phone", Number));
        Assert.Equal((0, "not_admin"), await Operate("admin", "revoke-role", "--user", UserId.ToString()));
    }

    [Theory]
    [InlineData("--user", "0193d5a0-0000-7000-8000-000000000002", "ADMIN_REQUIRES_VERIFIED_PHONE")]
    [InlineData("--user", "0193d5a0-0000-7000-8000-0000000000ff", "USER_NOT_FOUND")]
    [InlineData("--phone", "+237699999999", "USER_NOT_FOUND")]
    [InlineData("--phone", "699999999", "PHONE_NUMBER_INVALID")]
    public async Task UC070_R2_R3_the_operator_reads_why_a_grant_is_refused(string option, string value, string code)
    {
        Assert.Equal((1, code), await Operate("admin", "grant-role", option, value));
        Assert.Equal(0, await Count("SELECT count(*) FROM admin_audit_entries"));
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("admin", "grant-role")]
    [InlineData("admin", "grant-role", "--user", "pas-un-uuid")]
    [InlineData("admin", "grant-role", "--email", "awa@example.com")]
    [InlineData("admin", "delete", "--user", "0193d5a0-0000-7000-8000-000000000001")]
    public async Task A_command_that_is_not_understood_shows_the_usage_without_echoing_it(params string[] args)
    {
        var (exitCode, output) = await Operate(args);

        Assert.Equal(1, exitCode);
        Assert.StartsWith("Usage", output, StringComparison.Ordinal);
        Assert.DoesNotContain("awa@example.com", output, StringComparison.Ordinal);
    }

    private CvIaApiFactory Factory(IReadOnlyDictionary<string, string> settings) =>
        new(_connectionString, settings: settings, configureServices: services => services.AddSingleton<IStartupFilter, ProbeRoute>());

    private static string Token(Guid userId) => CvIaApiFactory.CreateToken(userId);

    private async Task<(int ExitCode, string Output)> Operate(params string[] args)
    {
        using var output = new StringWriter();
        var exitCode = await OperatorCommands.Run(_factory.Services, args, output, TestContext.Current.CancellationToken);
        return (exitCode, output.ToString().Trim());
    }

    private async Task<(HttpStatusCode Status, string Body)> Get(string path, string? token)
    {
        using var client = _factory.CreateClient();
        return await Get(client, path, token);
    }

    private static async Task<(HttpStatusCode Status, string Body)> Get(HttpClient client, string path, string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>Une requête comme le front l'envoie (en-tête CSRF) ; les en-têtes sont rendus sans la date.</summary>
    private async Task<(HttpStatusCode Status, string Problem, string Headers)> Call(string method, string path, string? token)
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Add("X-CvIa-Request", "1");
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var headers = response.Headers.Concat(response.Content.Headers)
            .Where(h => h.Key is not ("Date" or "Content-Length"))
            .Select(h => $"{h.Key}: {string.Join(",", h.Value)}")
            .Order(StringComparer.Ordinal);
        return (response.StatusCode, body.Length == 0 ? "" : Shape(body), string.Join("\n", headers));
    }

    /// <summary>Le ProblemDetails sans son identifiant de trace, propre à chaque requête.</summary>
    private static string Shape(string body)
    {
        using var document = JsonDocument.Parse(body);
        return string.Join(";", document.RootElement.EnumerateObject().Where(p => p.Name != "traceId").Select(p => $"{p.Name}={p.Value}"));
    }

    private async Task Execute(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private async Task<long> Count(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken), System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Ajoute la route témoin au vrai groupe admin, avant le pipeline de l'application.</summary>
    private sealed class ProbeRoute : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.UseEndpoints(endpoints => endpoints.MapGroup("/api/v1").MapAdminGroup().MapGet("/probe", () => Results.Ok()));
        };
    }
}