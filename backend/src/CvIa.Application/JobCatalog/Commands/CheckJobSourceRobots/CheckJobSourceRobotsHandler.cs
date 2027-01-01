using CvIa.Application.JobCatalog.Commands.SaveJobSourceRobots;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;

namespace CvIa.Application.JobCatalog.Commands.CheckJobSourceRobots;

/// <summary>La demande au site part hors de toute transaction ; seule l'écriture de sa réponse en a une.</summary>
public sealed class CheckJobSourceRobotsHandler(IJobSourceRepository sources, IRobotsFile robots, ICommandDispatcher commands)
    : ICommandHandler<CheckJobSourceRobotsCommand, SaveJobSourceRobotsResponse>
{
    public async Task<SaveJobSourceRobotsResponse> Handle(CheckJobSourceRobotsCommand command, CancellationToken cancellationToken)
    {
        var source = await sources.Get(command.SourceId, cancellationToken);
        if (!robots.IsOn)
        {
            throw new JobSiteReadingOff();
        }

        var listUrl = source.Access.ListUrl ?? throw new JobSourceLinkInvalid();
        var check = RobotsCheck.Of(await robots.Read(new Uri(listUrl), cancellationToken), new Uri(listUrl));
        return await commands.Send(
            new SaveJobSourceRobotsCommand(command.AdminId, source.Id, listUrl, check.Verdict, check.DelaySeconds), cancellationToken);
    }
}