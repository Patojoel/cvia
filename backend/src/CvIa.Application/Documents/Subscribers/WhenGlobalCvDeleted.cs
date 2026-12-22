using CvIa.Application.Documents.Commands.ForgetCvLayout;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Documents.Subscribers;

/// <summary>UC-037 : un CV global supprimé (<c>cv.global_cv_deleted</c>) emporte sa mise en page. <c>processed_events</c> garde ce consommateur.</summary>
public sealed class WhenGlobalCvDeleted(ICommandDispatcher commands) : IIntegrationEventConsumer<GlobalCvDeleted>
{
    public string Name => "documents.forget_layout";

    public Task Handle(GlobalCvDeleted integrationEvent, CancellationToken cancellationToken) =>
        commands.Send(new ForgetCvLayoutCommand(integrationEvent.UserId), cancellationToken);
}