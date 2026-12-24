using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;

namespace CvIa.Application.JobApplications.Commands.WithdrawApplicationSend;

/// <summary>Retire l'envoi ; sans autre envoi, la candidature n'a jamais existé.</summary>
public sealed class WithdrawApplicationSendHandler(IJobApplicationRepository applications)
    : ICommandHandler<WithdrawApplicationSendCommand, ApplicationSentResponse>
{
    public async Task<ApplicationSentResponse> Handle(WithdrawApplicationSendCommand command, CancellationToken cancellationToken)
    {
        if (await applications.FindOfOwner(command.UserId, command.ApplicationId, cancellationToken) is { } application
            && application.HasSend(command.SendId))
        {
            application.Withdraw(command.SendId, command.MayHaveLeft);
            await applications.Save(application, cancellationToken);
        }

        return new ApplicationSentResponse(command.ApplicationId, command.SendId);
    }
}