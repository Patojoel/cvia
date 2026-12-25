using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobApplications.Errors;

namespace CvIa.Application.JobApplications.Commands.SendApplication;

/// <summary>UC-090 : l'offre et le CV du compte (R1), une candidature par offre (R2). Le même envoi reçu deux fois ne se note qu'une fois.</summary>
public sealed class SendApplicationHandler(IJobApplicationRepository applications, IQueryDispatcher queries, TimeProvider clock)
    : ICommandHandler<SendApplicationCommand, ApplicationSentResponse>
{
    public async Task<ApplicationSentResponse> Handle(SendApplicationCommand command, CancellationToken cancellationToken)
    {
        var response = new ApplicationSentResponse(command.ApplicationId, command.SendId);
        var existing = await applications.FindOfOwner(command.UserId, command.ApplicationId, cancellationToken);
        if (existing is not null)
        {
            return existing.HasSend(command.SendId) ? response : throw new ApplicationAlreadyExists();
        }

        await ApplicationSource.Load(queries, command.UserId, command.OfferId, command.TailoredCvId, cancellationToken);
        if (await applications.ExistsForOffer(command.UserId, command.OfferId, cancellationToken))
        {
            throw new ApplicationAlreadyExists();
        }

        var send = command.Content.ToSend(command.SendId, clock.GetUtcNow());
        await applications.Save(
            JobApplication.Open(command.ApplicationId, command.UserId, command.OfferId, command.TailoredCvId, send), cancellationToken);
        return response;
    }
}