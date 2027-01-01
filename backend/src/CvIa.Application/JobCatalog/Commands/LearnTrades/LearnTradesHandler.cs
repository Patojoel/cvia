using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.LearnTrades;

public sealed class LearnTradesHandler(ITradeRepository trades, ICatalogPostingRepository postings, TimeProvider clock)
    : ICommandHandler<LearnTradesCommand, LearnTradesResponse>
{
    public async Task<LearnTradesResponse> Handle(LearnTradesCommand command, CancellationToken cancellationToken)
    {
        await trades.Learn(command.Names, clock.GetUtcNow(), cancellationToken);
        foreach (var (id, codes) in command.Postings)
        {
            await postings.AddTrades(id, codes, cancellationToken);
        }

        return new LearnTradesResponse(command.Names.Count, command.Postings.Count);
    }
}