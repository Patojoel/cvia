using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobApplications.Errors;

namespace CvIa.Application.JobApplications.Commands.SaveWrittenMessage;

/// <summary>Termine d'abord la tâche (débit du crédit réservé) : si elle avait déjà échoué, ses crédits sont rendus et rien n'est enregistré.</summary>
public sealed class SaveWrittenMessageHandler(IWrittenMessageRepository messages, ICommandDispatcher commands)
    : ICommandHandler<SaveWrittenMessageCommand, SaveWrittenMessageResponse>
{
    public async Task<SaveWrittenMessageResponse> Handle(SaveWrittenMessageCommand command, CancellationToken cancellationToken)
    {
        var message = await messages.FindOfOwner(command.UserId, command.MessageId, cancellationToken) ?? throw new WrittenMessageNotFound();
        if (message.JobId == command.JobId && (await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken)).IsCompleted)
        {
            message.Fill(command.Message);
            await messages.Save(message, cancellationToken);
        }

        return new SaveWrittenMessageResponse(message.Id);
    }
}