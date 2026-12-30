using CvIa.Application.Identity.Commands.IssueSignInCode;
using CvIa.Application.Identity.OtpDelivery;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Commands.RequestOtpCode;

public sealed class RequestOtpCodeHandler(OtpCodeDelivery delivery) : ICommandHandler<RequestOtpCodeCommand, RequestOtpCodeResponse>
{
    public async Task<RequestOtpCodeResponse> Handle(RequestOtpCodeCommand command, CancellationToken cancellationToken)
    {
        var issued = await delivery.IssueThenSend(new IssueSignInCodeCommand(command), cancellationToken);

        return new RequestOtpCodeResponse(
            command.Channel.Code(), issued.ExpiresInSeconds, issued.ResendAfterSeconds, issued.DeviceId, issued.DeviceIsNew);
    }
}