using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobApplications.Errors;

namespace CvIa.Application.JobApplications.Commands.RecordFollowUp;

public sealed class RecordFollowUpHandler(IJobApplicationRepository applications, TimeProvider clock)
    : ICommandHandler<RecordFollowUpCommand, ApplicationSendRecorded>
{
    public async Task<ApplicationSendRecorded> Handle(RecordFollowUpCommand command, CancellationToken cancellationToken)
    {
        var application = await applications.FindOfOwner(command.UserId, command.ApplicationId, cancellationToken) ?? throw new ApplicationNotFound();
        if (application.HasSend(command.SendId))
        {
            return new ApplicationSendRecorded(IsNew: false);
        }

        var content = command.Content;
        var send = ApplicationSend.Create(command.SendId, content.Channel, content.Recipient, content.Subject, content.Body, clock.GetUtcNow());
        application.FollowUp(send);
        await ApplicationQuota.Check(applications, command.UserId, send, cancellationToken);
        await applications.Save(application, cancellationToken);
        return new ApplicationSendRecorded(IsNew: true);
    }
}