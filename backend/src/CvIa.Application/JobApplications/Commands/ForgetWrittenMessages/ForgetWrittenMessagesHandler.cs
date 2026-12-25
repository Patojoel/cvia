using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;

namespace CvIa.Application.JobApplications.Commands.ForgetWrittenMessages;

public sealed class ForgetWrittenMessagesHandler(IWrittenMessageRepository messages) : ICommandHandler<ForgetWrittenMessagesCommand, ForgetWrittenMessagesResponse>
{
    public async Task<ForgetWrittenMessagesResponse> Handle(ForgetWrittenMessagesCommand command, CancellationToken cancellationToken)
    {
        await messages.DeleteAll(command.UserId, cancellationToken);
        return new ForgetWrittenMessagesResponse(command.UserId);
    }
}