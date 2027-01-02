using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using CvIa.Api.Shared.Operator;

using Npgsql;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>L'API vue par un admin : une base neuve, des comptes posés en SQL, le rôle accordé par la vraie commande d'exploitation.</summary>
internal sealed class AdminApi(string connectionString, CvIaApiFactory factory) : IAsyncDisposable
{
    public static readonly Guid AdminId = Guid.Parse("0193d5a0-0000-7000-8000-00000000ad01");

    public CvIaApiFactory Factory => factory;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static async Task<AdminApi> Start(
        PostgresFixture postgres,
        Action<Microsoft.Extensions.DependencyInjection.IServiceCollection>? configureServices = null,
        IReadOnlyDictionary<string, string>? settings = null)
    {
        var connectionString = await postgres.CreateMigratedDatabase();
        var api = new AdminApi(connectionString, new CvIaApiFactory(connectionString, configureServices: configureServices, settings: settings));
        await api.AddUser(AdminId, "+237600000001");
        using var output = new StringWriter();
        Assert.Equal(0, await OperatorCommands.Run(api.Factory.Services, ["admin", "grant-role", "--user", AdminId.ToString()], output, Ct));
        return api;
    }

    public ValueTask DisposeAsync() => factory.DisposeAsync();

    public Task AddUser(Guid userId, string? phoneNumber, string language = "fr") => Execute(
        "INSERT INTO users (id, country_code, ui_language, phone_number, version) " +
        $"VALUES ('{userId}', 'CM', '{language}', {(phoneNumber is null ? "NULL" : $"'{phoneNumber}'")}, 0)");

    public Task<(HttpStatusCode Status, JsonElement Body)> Get(string path, Guid? asUser = null) => Send(HttpMethod.Get, path, null, asUser);

    public Task<(HttpStatusCode Status, JsonElement Body)> Post(string path, string? json, string? idempotencyKey = null, Guid? asUser = null) =>
        Send(HttpMethod.Post, path, json, asUser, idempotencyKey);

    public Task<(HttpStatusCode Status, JsonElement Body)> Put(string path, string json, Guid? asUser = null) => Send(HttpMethod.Put, path, json, asUser);

    /// <summary>Sans jeton quand <paramref name="asUser"/> vaut <see cref="Guid.Empty"/> ; l'admin par défaut.</summary>
    public async Task<(HttpStatusCode Status, JsonElement Body)> Send(
        HttpMethod method, string path, string? json, Guid? asUser = null, string? idempotencyKey = null)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-CvIa-Request", "1");
        if (asUser != Guid.Empty)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CvIaApiFactory.CreateToken(asUser ?? AdminId));
        }

        if (idempotencyKey is not null)
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        using var response = await client.SendAsync(request, Ct);
        var text = await response.Content.ReadAsStringAsync(Ct);
        if (text.Length == 0)
        {
            return (response.StatusCode, default);
        }

        using var document = JsonDocument.Parse(text);
        return (response.StatusCode, document.RootElement.Clone());
    }

    public string ConnectionString => connectionString;

    public static string? Code(JsonElement problem) => problem.TryGetProperty("code", out var code) ? code.GetString() : null;

    /// <summary>Prépare des données. Deux minutes au lieu de 30 secondes : quelques tests insèrent des dizaines de milliers de lignes, sur un poste chargé.</summary>
    public async Task Execute(string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection) { CommandTimeout = 120 };
        await command.ExecuteNonQueryAsync(Ct);
    }

    public async Task<T> Scalar<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync(Ct))!;
    }
}