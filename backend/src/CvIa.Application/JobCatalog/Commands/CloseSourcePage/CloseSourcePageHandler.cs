using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.CloseSourcePage;

public sealed class CloseSourcePageHandler(ICatalogUpkeep upkeep)
    : ICommandHandler<CloseSourcePageCommand, CloseSourcePageResponse>
{
    public async Task<CloseSourcePageResponse> Handle(CloseSourcePageCommand command, CancellationToken cancellationToken)
    {
        await upkeep.ClosePage(command.ReadingId, command.PageId, cancellationToken);
        return new CloseSourcePageResponse(IsClosed: true);
    }
}