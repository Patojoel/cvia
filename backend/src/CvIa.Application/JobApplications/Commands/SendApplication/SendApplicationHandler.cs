using CvIa.Application.JobApplications.Commands.RecordApplicationSend;
using CvIa.Application.JobApplications.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;

namespace CvIa.Application.JobApplications.Commands.SendApplication;

/// <summary>
/// UC-090, en étapes : l'offre et le CV vérifiés, l'e-mail préparé, l'envoi enregistré et validé, puis l'e-mail remis au serveur
/// (<see cref="ApplicationDelivery"/>). Par WhatsApp ou leur site, le candidat a déjà envoyé : il n'y a rien à remettre.
/// </summary>
public sealed class SendApplicationHandler(ICommandDispatcher commands, IQueryDispatcher queries, IApplicationMailer mailer)
    : ICommandHandler<SendApplicationCommand, ApplicationSentResponse>
{
    public async Task<ApplicationSentResponse> Handle(SendApplicationCommand command, CancellationToken cancellationToken)
    {
        var source = await ApplicationSource.Load(queries, command.UserId, command.OfferId, command.TailoredCvId, cancellationToken);
        var mail = command.Content.Channel == ApplicationChannel.Email
            ? await ApplicationMailComposer.Compose(queries, command.UserId, source, command.Content, command.WithLetter, cancellationToken)
            : null;
        var recorded = await commands.Send(
            new RecordApplicationSendCommand(
                command.UserId, command.ApplicationId, command.SendId, command.OfferId, command.TailoredCvId, command.Content),
            cancellationToken);
        await ApplicationDelivery.Deliver(commands, mailer, command.UserId, command.ApplicationId, command.SendId, recorded, mail);
        return new ApplicationSentResponse(command.ApplicationId, command.SendId);
    }
}