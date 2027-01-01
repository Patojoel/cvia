using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.ReopenJobSource;

public sealed class ReopenJobSourceHandler(IJobSourceRepository sources, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<ReopenJobSourceCommand, ReopenJobSourceResponse>
{
    public async Task<ReopenJobSourceResponse> Handle(ReopenJobSourceCommand command, CancellationToken cancellationToken)
    {
        var source = await sources.Get(command.SourceId, cancellationToken);
        var isChanged = source.Reopen(command.WrittenAgreement, ids.NewId(), command.AdminId, clock.GetUtcNow());
        if (isChanged)
        {
            await sources.Save(source, cancellationToken);
        }

        return new ReopenJobSourceResponse(source.Id, isChanged);
    }
}