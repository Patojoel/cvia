using CvIa.Application.JobApplications.Commands.ForgetWrittenMessages;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.JobApplications.Subscribers;

/// <summary>UC-037 : un CV global supprimé (<c>cv.global_cv_deleted</c>) emporte les messages écrits à partir de lui.</summary>
public sealed class WhenGlobalCvDeleted(ICommandDispatcher commands) : IIntegrationEventConsumer<GlobalCvDeleted>
{
    public string Name => "job_applications.forget_written_messages";

    public Task Handle(GlobalCvDeleted integrationEvent, CancellationToken cancellationToken) =>
        commands.Send(new ForgetWrittenMessagesCommand(integrationEvent.UserId), cancellationToken);
}