using CvIa.Application.JobApplications.Commands.WithdrawApplicationSend;
using CvIa.Application.JobApplications.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobApplications.Errors;

namespace CvIa.Application.JobApplications;

/// <summary>L'envoi vient d'être enregistré, ou l'était déjà (renvoi du front) : dans ce cas rien ne repart.</summary>
public sealed record ApplicationSendRecorded(bool IsNew);

/// <summary>
/// UC-090 R8 : remet l'e-mail d'un envoi déjà enregistré. S'il ne part pas, l'envoi est retiré : la candidature n'est jamais montrée
/// comme envoyée à tort. Le client qui coupe la connexion n'arrête pas la remise, et seul un refus certain rend la place dans la limite
/// du jour (R7) : couper au bon moment ne donne pas d'envois en plus.
/// </summary>
public static class ApplicationDelivery
{
    public static async Task Deliver(
        ICommandDispatcher commands, IApplicationMailer mailer, Guid userId, Guid applicationId, Guid sendId,
        ApplicationSendRecorded recorded, ApplicationMail? mail)
    {
        if (!recorded.IsNew || mail is null)
        {
            return;
        }

        try
        {
            await mailer.Send(mail, CancellationToken.None);
        }
        catch (ApplicationNotSent)
        {
            await Withdraw(mayHaveLeft: false);
            throw;
        }
        catch
        {
            await Withdraw(mayHaveLeft: true);
            throw new ApplicationSendUncertain();
        }

        Task Withdraw(bool mayHaveLeft) =>
            commands.Send(new WithdrawApplicationSendCommand(userId, applicationId, sendId, mayHaveLeft), CancellationToken.None);
    }
}