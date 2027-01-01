using System.Diagnostics;

using CvIa.Api.Shared.Operator;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.IntegrationTests.Persistence;

/// <summary>UC-121 R2 : les données de départ des métiers sur PostgreSQL, et la lecture des noms.</summary>
public sealed class TradeRepositoryTests(PostgresFixture postgres) : IAsyncLifetime
{
    private AdminApi _api = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _api = await AdminApi.Start(postgres);

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC121_R2_the_whole_list_is_filled_within_a_minute_and_twice_doubles_nothing()
    {
        var watch = Stopwatch.StartNew();
        var first = await SeedTrades();
        var elapsed = watch.Elapsed;
        var names = await Count("trade_names");
        await _api.Execute("""
            INSERT INTO trade_names (name_key, trade_code, origin, created_at) VALUES ('teneur de grand livre', '2411', 'ai', now())
            """);

        var second = await SeedTrades();

        Assert.True(elapsed < TimeSpan.FromMinutes(1), elapsed.ToString());
        Assert.Equal(first, second);
        Assert.Equal($"trades 635 names {names}", first);
        Assert.Equal(635L, await Count("trades"));
        Assert.Equal(names + 1, await Count("trade_names"));
        Assert.Equal("ai", await _api.Scalar<string>("SELECT origin FROM trade_names WHERE name_key = 'teneur de grand livre'"));
    }

    [Theory]
    [InlineData("Comptable", "2411")]
    [InlineData("Accountant", "2411")]
    [InlineData("Comptable senior bilingue (H/F)", "2411")]
    [InlineData("Caissière", "5230")]
    [InlineData("Caissiers", "5230")]
    [InlineData("Community Manager", "cvia-social-media")]
    [InlineData("Infirmière", "2221")]
    [InlineData("Directeur, voiture avec chauffeur", null)]
    [InlineData("Agent", null)]
    public async Task UC121_R2_a_title_finds_its_trade_in_the_real_list(string title, string? code)
    {
        await SeedTrades();

        var codes = await Find(title);

        Assert.Equal(code, codes.Count == 0 ? null : codes[0]);
    }

    private async Task<IReadOnlyList<string>> Find(string title)
    {
        await using var scope = _api.Factory.Services.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<ITradeNames>();
        return TradeFinder.Find(title, await reader.Find(TradeFinder.Keys(title), Ct));
    }

    private async Task<string> SeedTrades()
    {
        using var output = new StringWriter();
        Assert.Equal(0, await OperatorCommands.Run(_api.Factory.Services, ["catalog", "seed-trades"], output, Ct));
        return output.ToString().Trim();
    }

    private Task<long> Count(string table) => _api.Scalar<long>($"SELECT count(*) FROM {table}");
}