using CvIa.Application.Identity.Commands.IssuePhoneNumberCode;
using CvIa.Application.Identity.OtpDelivery;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Commands.RequestPhoneNumberCode;

/// <summary>
/// UC-012 : envoie un code d'ajout, lié au compte qui le demande (R6), dans la langue du compte (R9).
/// Les limites et le blocage sont ceux du numéro, communs avec la connexion (R3, Q3).
/// </summary>
public sealed class RequestPhoneNumberCodeHandler(OtpCodeDelivery delivery) : ICommandHandler<RequestPhoneNumberCodeCommand, RequestPhoneNumberCodeResponse>
{
    public async Task<RequestPhoneNumberCodeResponse> Handle(RequestPhoneNumberCodeCommand command, CancellationToken cancellationToken)
    {
        var issued = await delivery.IssueThenSend(new IssuePhoneNumberCodeCommand(command), cancellationToken);

        return new RequestPhoneNumberCodeResponse(
            command.Channel.Code(), issued.ExpiresInSeconds, issued.ResendAfterSeconds, issued.DeviceId, issued.DeviceIsNew);
    }
}