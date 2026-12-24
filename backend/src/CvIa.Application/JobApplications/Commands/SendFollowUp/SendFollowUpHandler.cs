using CvIa.Application.JobApplications.Commands.RecordFollowUp;
using CvIa.Application.JobApplications.Ports;
using CvIa.Application.JobApplications.Queries.GetMyApplication;
using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;

namespace CvIa.Application.JobApplications.Commands.SendFollowUp;

/// <summary>UC-092 : mêmes étapes que le premier envoi. Un CV adapté supprimé depuis est remplacé par le CV global.</summary>
public sealed class SendFollowUpHandler(ICommandDispatcher commands, IQueryDispatcher queries, IApplicationMailer mailer)
    : ICommandHandler<SendFollowUpCommand, ApplicationSentResponse>
{
    public async Task<ApplicationSentResponse> Handle(SendFollowUpCommand command, CancellationToken cancellationToken)
    {
        var application = await queries.Send(new GetMyApplicationQuery(command.UserId, command.ApplicationId), cancellationToken);
        ApplicationMail? mail = null;
        if (command.Content.Channel == ApplicationChannel.Email)
        {
            var source = await ApplicationSource.Load(queries, command.UserId, application.OfferId, application.TailoredCvId, cancellationToken);
            mail = await ApplicationMailComposer.Compose(queries, command.UserId, source, command.Content, withLetter: false, cancellationToken);
        }

        var recorded = await commands.Send(
            new RecordFollowUpCommand(command.UserId, command.ApplicationId, command.SendId, command.Content), cancellationToken);
        await ApplicationDelivery.Deliver(commands, mailer, command.UserId, command.ApplicationId, command.SendId, recorded, mail);
        return new ApplicationSentResponse(command.ApplicationId, command.SendId);
    }
}