using CvIa.Application.JobCatalog.Night;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.DiscardRefusingSource;

public sealed class DiscardRefusingSourceHandler(IJobSourceRepository sources, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<DiscardRefusingSourceCommand, DiscardRefusingSourceResponse>
{
    public async Task<DiscardRefusingSourceResponse> Handle(
        DiscardRefusingSourceCommand command, CancellationToken cancellationToken)
    {
        var source = await sources.Get(command.SourceId, cancellationToken);
        var isDiscarded = source.DiscardByRefusal(command.Refusal == NightStops.RobotsForbidden, ids.NewId(), clock.GetUtcNow());
        if (isDiscarded)
        {
            await sources.Save(source, cancellationToken);
        }

        return new DiscardRefusingSourceResponse(isDiscarded);
    }
}