using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql;

namespace CvIa.IntegrationTests.Persistence;

public sealed class CountriesTableTests(PostgresFixture postgres)
{
    [Fact]
    public async Task The_migration_seeds_five_countries_and_only_Cameroon_is_active()
    {
        await using var connection = await Open();

        var seeded = await Query(connection, "SELECT code FROM countries ORDER BY code");
        var active = await Query(connection, "SELECT code FROM countries WHERE is_active");

        Assert.Equal(["BF", "BJ", "CI", "CM", "GH", "NG", "SN"], seeded);
        Assert.Equal(["CM"], active);
    }

    [Fact]
    public async Task UC111_R2_Cameroon_receives_its_codes_by_WhatsApp_only()
    {
        await using var connection = await Open();

        var channels = await Query(connection, "SELECT array_to_string(otp_channels, ',') FROM countries WHERE code = 'CM'");

        Assert.Equal(["whatsapp"], channels);
    }

    [Fact]
    public async Task UC111_the_WhatsApp_migration_can_be_undone()
    {
        var connectionString = await postgres.CreateMigratedDatabase();
        var options = new DbContextOptionsBuilder<CvIaDbContext>().UseNpgsql(connectionString).UseSnakeCaseNamingConvention().Options;
        await using var db = new CvIaDbContext(options);
        var cancellationToken = TestContext.Current.CancellationToken;

        await db.GetService<IMigrator>().MigrateAsync("NotchPayForCameroon", cancellationToken);
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        Assert.Equal(["sms"], await Query(connection, "SELECT array_to_string(otp_channels, ',') FROM countries WHERE code = 'CM'"));
        await db.Database.MigrateAsync(cancellationToken);
        Assert.Equal(["whatsapp"], await Query(connection, "SELECT array_to_string(otp_channels, ',') FROM countries WHERE code = 'CM'"));
    }

    [Theory]
    [InlineData("'{}'")]
    [InlineData("'{telegram}'")]
    public async Task The_database_refuses_a_country_without_a_known_channel(string channels)
    {
        await using var connection = await Open();

        var error = await Assert.ThrowsAsync<PostgresException>(() => Execute(connection,
            $"INSERT INTO countries VALUES ('ZZ', '999', 9, {channels}, 'fr', false)"));

        Assert.Equal("23514", error.SqlState);
    }

    [Fact]
    public async Task The_database_refuses_an_unknown_default_language()
    {
        await using var connection = await Open();

        var error = await Assert.ThrowsAsync<PostgresException>(() => Execute(connection,
            "INSERT INTO countries VALUES ('ZZ', '999', 9, '{sms}', 'es', false)"));

        Assert.Equal("23514", error.SqlState);
    }

    private async Task<NpgsqlConnection> Open()
    {
        var connection = new NpgsqlConnection(await postgres.CreateMigratedDatabase());
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        return connection;
    }

    private static async Task Execute(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<List<string>> Query(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var rows = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            rows.Add(reader.GetString(0));
        }

        return rows;
    }
}