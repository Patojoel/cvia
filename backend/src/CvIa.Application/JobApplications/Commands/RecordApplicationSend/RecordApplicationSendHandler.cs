using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobApplications.Errors;

namespace CvIa.Application.JobApplications.Commands.RecordApplicationSend;

/// <summary>UC-090 : une candidature par offre (R2), 10 e-mails sur 24 heures (R7). Le même envoi reçu deux fois ne s'enregistre qu'une fois.</summary>
public sealed class RecordApplicationSendHandler(IJobApplicationRepository applications, TimeProvider clock)
    : ICommandHandler<RecordApplicationSendCommand, ApplicationSendRecorded>
{
    public async Task<ApplicationSendRecorded> Handle(RecordApplicationSendCommand command, CancellationToken cancellationToken)
    {
        if (await applications.FindOfOwner(command.UserId, command.ApplicationId, cancellationToken) is { } existing
            && existing.HasSend(command.SendId))
        {
            return new ApplicationSendRecorded(IsNew: false);
        }

        if (await applications.ExistsForOffer(command.UserId, command.OfferId, cancellationToken))
        {
            throw new ApplicationAlreadyExists();
        }

        var now = clock.GetUtcNow();
        var content = command.Content;
        var send = ApplicationSend.Create(command.SendId, content.Channel, content.Recipient, content.Subject, content.Body, now);
        await ApplicationQuota.Check(applications, command.UserId, send, cancellationToken);
        await applications.Save(
            JobApplication.Open(command.ApplicationId, command.UserId, command.OfferId, command.TailoredCvId, send), cancellationToken);
        return new ApplicationSendRecorded(IsNew: true);
    }
}