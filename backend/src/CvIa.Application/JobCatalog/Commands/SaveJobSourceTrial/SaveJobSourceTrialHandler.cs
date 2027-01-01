using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.SaveJobSourceTrial;

/// <summary>
/// Un refus gardé sur la source, active ou non : robots.txt qui interdit la liste, ou le site qui répond 401, 403 ou 451 sur la liste ou
/// une page (UC-119 R7, R11).
/// </summary>
public sealed class SaveJobSourceTrialHandler(
    IJobSourceRepository sources, IJobSourceTrialRepository trials, ICommandDispatcher commands, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<SaveJobSourceTrialCommand, SaveJobSourceTrialResponse>
{
    public async Task<SaveJobSourceTrialResponse> Handle(SaveJobSourceTrialCommand command, CancellationToken cancellationToken)
    {
        await trials.SaveReport(command.JobId, command.Report, cancellationToken);
        var isForbidden = command.Report.Failure == "robots_forbidden";
        if (isForbidden || command.Report.IsBlockedBySite)
        {
            var source = await sources.Get(command.SourceId, cancellationToken);
            if (source.Access.Revision == command.Revision && source.Access.ListUrl is { } listUrl)
            {
                if (isForbidden)
                {
                    source.RecordRobots(
                        listUrl, new RobotsCheck(RobotsVerdicts.Forbidden, null), ids.NewId(), command.AdminId, clock.GetUtcNow());
                }
                else
                {
                    source.RefuseBySite(ids.NewId(), command.AdminId, clock.GetUtcNow());
                }

                await sources.Save(source, cancellationToken);
            }
        }

        await commands.Send(new CompleteAiJobCommand(command.AdminId, command.JobId), cancellationToken);
        return new SaveJobSourceTrialResponse(command.JobId, IsSaved: true);
    }
}