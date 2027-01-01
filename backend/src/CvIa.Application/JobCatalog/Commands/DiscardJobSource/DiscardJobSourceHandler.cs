using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.DiscardJobSource;

public sealed class DiscardJobSourceHandler(IJobSourceRepository sources, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<DiscardJobSourceCommand, DiscardJobSourceResponse>
{
    public async Task<DiscardJobSourceResponse> Handle(DiscardJobSourceCommand command, CancellationToken cancellationToken)
    {
        var source = await sources.Get(command.SourceId, cancellationToken);
        var isChanged = source.Discard(command.Reason, ids.NewId(), command.AdminId, clock.GetUtcNow());
        if (isChanged)
        {
            await sources.Save(source, cancellationToken);
        }

        return new DiscardJobSourceResponse(source.Id, isChanged);
    }
}