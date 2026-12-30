using CvIa.Application.Portfolios.Commands.UnpublishSite;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Portfolios.Subscribers;

/// <summary>UC-110 R7 : un CV global supprimé (<c>cv.global_cv_deleted</c>) retire le site qui le montrait.</summary>
public sealed class WhenGlobalCvDeleted(ICommandDispatcher commands) : IIntegrationEventConsumer<GlobalCvDeleted>
{
    public string Name => "portfolios.unpublish_site";

    public Task Handle(GlobalCvDeleted integrationEvent, CancellationToken cancellationToken) =>
        commands.Send(new UnpublishSiteCommand(integrationEvent.UserId, integrationEvent.OccurredAt), cancellationToken);
}