using CvIa.Application.Billing.Queries.GetMyCreditPacks;
using CvIa.Infrastructure;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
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

    [Theory]
    [InlineData("fr", "Découverte")]
    [InlineData("en", "Discovery")]
    public async Task S1_S2_R4_Cameroon_has_three_named_packs_in_XAF_in_order_and_Standard_is_featured(string language, string first)
    {
        var packs = await Read("CM", language);

        Assert.Equal("XAF", packs.Currency);
        Assert.Equal([first, "Standard", "Pro"], packs.Packs.Select(p => p.Name));
        Assert.Equal([10, 30, 70], packs.Packs.Select(p => p.Credits));
        Assert.Equal([1_000L, 2_500L, 5_000L], packs.Packs.Select(p => p.PriceMinor));
        Assert.Equal(["Standard"], packs.Packs.Where(p => p.IsFeatured).Select(p => p.Name));
    }

    [Fact]
    public async Task UC079_R1_a_pack_off_sale_is_not_read()
    {
        await Execute("UPDATE credit_packs SET is_on_sale = false WHERE position = 2");

        Assert.Equal([10, 70], (await Read("CM")).Packs.Select(p => p.Credits));
    }

    [Fact]
    public async Task UC078_the_packs_settings_survive_a_step_back_and_forth_of_the_migration()
    {
        var options = new DbContextOptionsBuilder<CvIaDbContext>().UseNpgsql(_connectionString).UseSnakeCaseNamingConvention().Options;
        await using var db = new CvIaDbContext(options);
        var migrator = db.GetService<IMigrator>();

        await migrator.MigrateAsync("20261225073100_CreditAdjustments", TestContext.Current.CancellationToken);
        await migrator.MigrateAsync(cancellationToken: TestContext.Current.CancellationToken);

        var packs = await Read("CM", "en");
        Assert.Equal(["Discovery", "Standard", "Pro"], packs.Packs.Select(p => p.Name));
        Assert.Equal(["Standard"], packs.Packs.Where(p => p.IsFeatured).Select(p => p.Name));
    }

    [Theory]
    [InlineData("CI")]
    [InlineData("SN")]
    [InlineData("BJ")]
    [InlineData("BF")]
    public async Task UC115_R2_the_cfa_countries_are_ready_with_the_packs_of_cameroon(string country)
    {
        var cameroon = await Read("CM");
        var prepared = await Read(country);

        Assert.Equal(("XAF", "XOF"), (cameroon.Currency, prepared.Currency));
        Assert.Equal(
            cameroon.Packs.Select(p => (p.Name, p.Credits, p.PriceMinor, p.IsFeatured)), prepared.Packs.Select(p => (p.Name, p.Credits, p.PriceMinor, p.IsFeatured)));
    }

    [Fact]
    public async Task R6_a_country_without_packs_reads_no_currency_and_no_pack()
    {
        await Execute("INSERT INTO billing_countries (country_code, welcome_bonus_credits, currency) VALUES ('GH', 0, 'GHS')");

        Assert.Equal(CreditPacksReadModel.None, await Read("GH"));
        Assert.Equal(CreditPacksReadModel.None, await Read("NG"));
    }

    [Fact]
    public async Task R3_the_database_refuses_to_feature_the_pack_of_another_country()
    {
        await Execute("INSERT INTO billing_countries (country_code, welcome_bonus_credits, currency) VALUES ('GH', 0, 'GHS')");

        var error = await Assert.ThrowsAsync<PostgresException>(() =>
            Execute("UPDATE billing_countries SET featured_pack_id = '0193f2c0-0000-7000-8000-000000000001' WHERE country_code = 'GH'"));

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, error.SqlState);
    }

    [Theory]
    [InlineData(0, 1_000)]
    [InlineData(1_001, 1_000)]
    [InlineData(10, 0)]
    public async Task R2_the_database_refuses_a_pack_outside_the_credit_bounds_or_without_price(int credits, long priceMinor)
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => Execute(
            "INSERT INTO credit_packs (id, country_code, credits, price_minor, position, is_on_sale) " +
            $"VALUES ('{Guid.CreateVersion7()}', 'CM', {credits}, {priceMinor}, 9, false)"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
    }

    [Fact]
    public async Task R2_a_billing_country_needs_an_ISO_currency()
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => Execute("UPDATE billing_countries SET currency = 'xaf' WHERE country_code = 'CM'"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
    }

    // --- Mise en place ---

    private async Task<CreditPacksReadModel> Read(string countryCode, string language = "fr")
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICreditPacksReader>()
            .ForCountry(countryCode, language, TestContext.Current.CancellationToken);
    }

    private async Task Execute(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}