using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Application.Portfolios.Commands.SaveProjectDescription;

/// <summary>Termine d'abord la tâche (débit du crédit réservé) : si elle avait déjà échoué, ses crédits sont rendus et rien n'est enregistré.</summary>
public sealed class SaveProjectDescriptionHandler(IProjectDescriptionRepository descriptions, ICommandDispatcher commands)
    : ICommandHandler<SaveProjectDescriptionCommand, SaveProjectDescriptionResponse>
{
    public async Task<SaveProjectDescriptionResponse> Handle(SaveProjectDescriptionCommand command, CancellationToken cancellationToken)
    {
        var description = await descriptions.FindOfOwner(command.UserId, command.DescriptionId, cancellationToken)
            ?? throw new ProjectDescriptionNotFound();
        if (description.JobId == command.JobId && (await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken)).IsCompleted)
        {
            description.Fill(command.Text);
            await descriptions.Save(description, cancellationToken);
        }

        return new SaveProjectDescriptionResponse(description.Id);
    }
}