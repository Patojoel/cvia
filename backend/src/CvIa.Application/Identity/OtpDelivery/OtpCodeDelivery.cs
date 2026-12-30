using CvIa.Application.Identity.Commands.WithdrawOtpCode;
using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.Identity.OtpDelivery;

/// <summary>
/// UC-111 : l'enchaînement commun aux trois demandes de code. Le code est écrit et compté dans une transaction courte, puis envoyé hors
/// transaction : ni connexion ni verrou tenus pendant l'appel, et un nouvel essai de la base ne renvoie jamais de message. Un envoi qui a
/// certainement échoué retire le code (UC-002 R11), sauf si un code a déjà été essayé entre-temps ; dans le doute, l'expéditeur rend la main et le code reste compté.
/// </summary>
public sealed class OtpCodeDelivery(ICommandDispatcher commands, IOtpSender sender)
{
    public async Task<IssuedOtpCode> IssueThenSend(ICommand<IssuedOtpCode> issue, CancellationToken cancellationToken)
    {
        var issued = await commands.Send(issue, cancellationToken);
        try
        {
            // Sans le jeton de l'appelant : son départ ne doit ni couper l'envoi ni fausser le compte.
            await sender.Send(issued.Message, CancellationToken.None);
        }
        catch (DomainError)
        {
            await commands.Send(new WithdrawOtpCodeCommand(issued.CodeId), CancellationToken.None);
            throw;
        }

        return issued;
    }
}