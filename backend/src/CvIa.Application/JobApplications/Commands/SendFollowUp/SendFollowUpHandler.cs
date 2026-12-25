using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobApplications.Errors;

namespace CvIa.Application.JobApplications.Commands.SendFollowUp;

/// <summary>UC-092 : la même relance reçue deux fois ne se note qu'une fois.</summary>
public sealed class SendFollowUpHandler(IJobApplicationRepository applications, TimeProvider clock)
    : ICommandHandler<SendFollowUpCommand, ApplicationSentResponse>
{
    public async Task<ApplicationSentResponse> Handle(SendFollowUpCommand command, CancellationToken cancellationToken)
    {
        var application = await applications.FindOfOwner(command.UserId, command.ApplicationId, cancellationToken) ?? throw new ApplicationNotFound();
        if (!application.HasSend(command.SendId))
        {
            application.FollowUp(command.Content.ToSend(command.SendId, clock.GetUtcNow()));
            await applications.Save(application, cancellationToken);
        }

        return new ApplicationSentResponse(command.ApplicationId, command.SendId);
    }
}