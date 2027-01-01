using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.ActivateJobSource;

public sealed class ActivateJobSourceHandler(
    IJobSourceRepository sources, IJobSourceTrialRepository trials, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<ActivateJobSourceCommand, ActivateJobSourceResponse>
{
    public async Task<ActivateJobSourceResponse> Handle(ActivateJobSourceCommand command, CancellationToken cancellationToken)
    {
        var source = await sources.Get(command.SourceId, cancellationToken);
        var hasTrial = await trials.HasSucceeded(source.Id, source.Access.Revision, cancellationToken);
        var isActivated = source.Activate(hasTrial, ids.NewId(), command.AdminId, clock.GetUtcNow());
        if (isActivated)
        {
            await sources.Save(source, cancellationToken);
        }

        return new ActivateJobSourceResponse(source.Id, isActivated);
    }
}