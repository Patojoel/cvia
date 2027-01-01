using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.SweepCatalog;

public sealed class SweepCatalogHandler(ICatalogUpkeep upkeep, TimeProvider clock)
    : ICommandHandler<SweepCatalogCommand, SweepCatalogResponse>
{
    public async Task<SweepCatalogResponse> Handle(SweepCatalogCommand command, CancellationToken cancellationToken)
    {
        return new SweepCatalogResponse(await upkeep.Sweep(command.Sweep, command.Night, clock.GetUtcNow(), cancellationToken));
    }
}