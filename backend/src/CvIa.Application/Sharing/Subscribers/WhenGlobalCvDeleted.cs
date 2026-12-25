using CvIa.Application.Shared;
using CvIa.Application.Sharing.Commands.CloseCvLinks;
using CvIa.Domain.Cv;

namespace CvIa.Application.Sharing.Subscribers;

/// <summary>UC-037 : un CV global supprimé (<c>cv.global_cv_deleted</c>) ferme les pages publiques qui le montraient.</summary>
public sealed class WhenGlobalCvDeleted(ICommandDispatcher commands) : IIntegrationEventConsumer<GlobalCvDeleted>
{
    public string Name => "sharing.close_cv_links";

    public Task Handle(GlobalCvDeleted integrationEvent, CancellationToken cancellationToken) =>
        commands.Send(new CloseCvLinksCommand(integrationEvent.UserId), cancellationToken);
}