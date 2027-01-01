using CvIa.Application.JobCatalog.Commands.SeedTrades;
using CvIa.Domain.JobCatalog;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-121 R2 : le remplissage de la liste des métiers.</summary>
public sealed class SeedTradesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 9, 0, 0, TimeSpan.Zero);

    private readonly InMemoryTrades _trades = new();

    [Fact]
    public async Task UC121_R2_filling_the_trades_twice_doubles_nothing_and_keeps_what_the_service_learnt()
    {
        _trades.Names.Add(new TradeName("teneur de livre", "2411"), ("ai", Now.AddDays(-1)));
        var handler = new SeedTradesHandler(
            new FixedTradeSeedFile(new TradeSeed("2411", "Comptables", "Accountants", ["Comptables", "Teneur de livres"])),
            _trades,
            new FakeTimeProvider(Now));

        await handler.Handle(new SeedTradesCommand(), TestContext.Current.CancellationToken);
        var again = await handler.Handle(new SeedTradesCommand(), TestContext.Current.CancellationToken);

        Assert.Equal(new SeedTradesResponse(1, 2), again);
        Assert.Single(_trades.Trades);
        Assert.Equal(("seed", Now), _trades.Names[new TradeName("comptable", "2411")]);
        Assert.Equal(("ai", Now.AddDays(-1)), _trades.Names[new TradeName("teneur de livre", "2411")]);
        Assert.Equal(2, _trades.Names.Count);
    }
}