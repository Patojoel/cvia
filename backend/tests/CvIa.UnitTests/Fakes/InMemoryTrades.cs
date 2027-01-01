using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;

namespace CvIa.UnitTests.Fakes;

/// <summary>Comme la base : ni doublon, ni effacement, l'origine d'un nom déjà connu ne change pas.</summary>
internal sealed class InMemoryTrades : ITradeRepository
{
    public Dictionary<string, Trade> Trades { get; } = [];

    public Dictionary<TradeName, (string Origin, DateTimeOffset At)> Names { get; } = [];

    public Task Seed(IReadOnlyList<Trade> trades, IReadOnlyList<TradeName> names, DateTimeOffset at, CancellationToken cancellationToken)
    {
        foreach (var trade in trades)
        {
            Trades[trade.Code] = trade;
        }

        foreach (var name in names)
        {
            Names.TryAdd(name, ("seed", at));
        }

        return Task.CompletedTask;
    }

    public Task Learn(IReadOnlyList<TradeName> names, DateTimeOffset at, CancellationToken cancellationToken)
    {
        foreach (var name in names)
        {
            Names.TryAdd(name, ("ai", at));
        }

        return Task.CompletedTask;
    }
}

internal sealed class FixedTradeSeedFile(params TradeSeed[] seeds) : ITradeSeedFile
{
    public IReadOnlyList<TradeSeed> Read() => seeds;
}