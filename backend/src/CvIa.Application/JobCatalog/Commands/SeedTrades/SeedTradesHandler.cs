using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.SeedTrades;

public sealed class SeedTradesHandler(ITradeSeedFile file, ITradeRepository trades, TimeProvider clock)
    : ICommandHandler<SeedTradesCommand, SeedTradesResponse>
{
    public async Task<SeedTradesResponse> Handle(SeedTradesCommand command, CancellationToken cancellationToken)
    {
        var seeds = file.Read();
        var names = TradeNames.Of(seeds);
        await trades.Seed(
            [.. seeds.Select(seed => new Trade(seed.Code, seed.NameFr, seed.NameEn))], names, clock.GetUtcNow(), cancellationToken);
        return new SeedTradesResponse(seeds.Count, names.Count);
    }
}