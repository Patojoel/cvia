using CvIa.Application.Billing.Queries.GetMyCreditPacks;
using CvIa.Infrastructure;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace CvIa.IntegrationTests.Persistence;

/// <summary>UC-022 sur PostgreSQL : le seed du Cameroun, la lecture par pays et les contraintes de la table <c>credit_packs</c>.</summary>
public sealed class CreditPacksTests(PostgresFixture postgres) : IAsyncLifetime
{
    private string _connectionString = null!;
    private ServiceProvider _services = null!;

    public async ValueTask InitializeAsync()
    {
        _connectionString = await postgres.CreateMigratedDatabase();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:CvIa"] = _connectionString }).Build();
        _services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(configuration)
            .AddInfrastructure(configuration)
            .AddSingleton(TimeProvider.System)
            .BuildServiceProvider();
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    [Fact]
    public async Task S1_S2_R4_Cameroon_has_three_packs_in_XAF_in_order_and_Standard_is_featured()
    {
        var packs = await Read("CM");

        Assert.Equal("XAF", packs.Currency);
        Assert.Equal(["discovery", "standard", "pro"], packs.Packs.Select(p => p.Code));
        Assert.Equal([10, 30, 70], packs.Packs.Select(p => p.Credits));
        Assert.Equal([1_000L, 2_500L, 5_000L], packs.Packs.Select(p => p.PriceMinor));
        Assert.Equal(["standard"], packs.Packs.Where(p => p.IsFeatured).Select(p => p.Code));
    }

    [Fact]
    public async Task R6_a_country_without_packs_reads_no_currency_and_no_pack()
    {
        await Execute("INSERT INTO billing_countries (country_code, welcome_bonus_credits, currency) VALUES ('SN', 0, 'XOF')");

        Assert.Equal(CreditPacksReadModel.None, await Read("SN"));
        Assert.Equal(CreditPacksReadModel.None, await Read("GH"));
    }

    [Fact]
    public async Task R3_the_database_refuses_a_second_featured_pack_in_a_country()
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => Insert("max", 100, 9_000, 4, featured: true));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
    }

    [Theory]
    [InlineData("zero", 0, 1_000)]
    [InlineData("free", 10, 0)]
    [InlineData("Bad-Code", 10, 1_000)]
    public async Task R2_the_database_refuses_a_pack_without_credits_without_price_or_with_a_bad_code(string code, int credits, long priceMinor)
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => Insert(code, credits, priceMinor, 9, featured: false));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
    }

    [Fact]
    public async Task R4_two_packs_of_a_country_never_share_a_position()
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => Insert("other", 15, 1_500, 1, featured: false));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
    }

    [Fact]
    public async Task R2_a_billing_country_needs_an_ISO_currency()
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => Execute("UPDATE billing_countries SET currency = 'xaf' WHERE country_code = 'CM'"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
    }

    // --- Mise en place ---

    private async Task<CreditPacksReadModel> Read(string countryCode)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICreditPacksReader>().ForCountry(countryCode, TestContext.Current.CancellationToken);
    }

    private Task Insert(string code, int credits, long priceMinor, short position, bool featured) => Execute(
        "INSERT INTO credit_packs (id, country_code, code, credits, price_minor, position, is_featured) " +
        $"VALUES ('{Guid.CreateVersion7()}', 'CM', '{code}', {credits}, {priceMinor}, {position}, {featured})");

    private async Task Execute(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}