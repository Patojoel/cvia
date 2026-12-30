using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Commands.WithdrawOtpCode;

public sealed class WithdrawOtpCodeHandler(IOneTimeCodeRepository codes)
    : ICommandHandler<WithdrawOtpCodeCommand, WithdrawOtpCodeResponse>
{
    public async Task<WithdrawOtpCodeResponse> Handle(WithdrawOtpCodeCommand command, CancellationToken cancellationToken)
    {
        await codes.Withdraw(command.CodeId, cancellationToken);
        return new WithdrawOtpCodeResponse(IsWithdrawn: true);
    }
}