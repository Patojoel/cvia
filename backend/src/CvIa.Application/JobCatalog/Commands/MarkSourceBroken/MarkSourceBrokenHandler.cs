using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.MarkSourceBroken;

public sealed class MarkSourceBrokenHandler(IJobSourceRepository sources, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<MarkSourceBrokenCommand, MarkSourceBrokenResponse>
{
    public async Task<MarkSourceBrokenResponse> Handle(MarkSourceBrokenCommand command, CancellationToken cancellationToken)
    {
        var source = await sources.Get(command.SourceId, cancellationToken);
        var isBroken = source.MarkBroken(command.FailedNights, ids.NewId(), clock.GetUtcNow());
        if (isBroken)
        {
            await sources.Save(source, cancellationToken);
        }

        return new MarkSourceBrokenResponse(isBroken);
    }
}