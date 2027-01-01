using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.StopJobSource;

public sealed class StopJobSourceHandler(IJobSourceRepository sources, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<StopJobSourceCommand, StopJobSourceResponse>
{
    public async Task<StopJobSourceResponse> Handle(StopJobSourceCommand command, CancellationToken cancellationToken)
    {
        var source = await sources.Get(command.SourceId, cancellationToken);
        var isStopped = source.Stop(command.Reason, ids.NewId(), command.AdminId, clock.GetUtcNow());
        if (isStopped)
        {
            await sources.Save(source, cancellationToken);
        }

        return new StopJobSourceResponse(source.Id, isStopped);
    }
}