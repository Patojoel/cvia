using CvIa.Application.Identity.Commands.IssueAccountDeletionCode;
using CvIa.Application.Identity.OtpDelivery;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Commands.RequestAccountDeletionCode;

/// <summary>
/// UC-010 R1, R2, R3 : envoie sur le numéro du compte un code de suppression, lié au compte, dans la langue du compte (UC-007a R9).
/// Un compte sans numéro confirme par Google. Limites et blocage : ceux du numéro, communs avec la connexion.
/// </summary>
public sealed class RequestAccountDeletionCodeHandler(OtpCodeDelivery delivery) : ICommandHandler<RequestAccountDeletionCodeCommand, RequestAccountDeletionCodeResponse>
{
    public async Task<RequestAccountDeletionCodeResponse> Handle(RequestAccountDeletionCodeCommand command, CancellationToken cancellationToken)
    {
        var issued = await delivery.IssueThenSend(new IssueAccountDeletionCodeCommand(command), cancellationToken);

        return new RequestAccountDeletionCodeResponse(
            command.Channel.Code(), issued.ExpiresInSeconds, issued.ResendAfterSeconds, issued.DeviceId, issued.DeviceIsNew);
    }
}