using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.SaveJobSourceRobots;

public sealed class SaveJobSourceRobotsHandler(IJobSourceRepository sources, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<SaveJobSourceRobotsCommand, SaveJobSourceRobotsResponse>
{
    public async Task<SaveJobSourceRobotsResponse> Handle(SaveJobSourceRobotsCommand command, CancellationToken cancellationToken)
    {
        var source = await sources.Get(command.SourceId, cancellationToken);
        var at = clock.GetUtcNow();
        source.RecordRobots(command.CheckedUrl, new RobotsCheck(command.Verdict, command.DelaySeconds), ids.NewId(), command.AdminId, at);
        await sources.Save(source, cancellationToken);
        return new SaveJobSourceRobotsResponse(command.Verdict, command.DelaySeconds, at);
    }
}