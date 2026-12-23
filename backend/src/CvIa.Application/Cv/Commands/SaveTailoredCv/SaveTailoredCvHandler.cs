using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.SaveTailoredCv;

/// <summary>Enregistre le contenu et termine la tâche (débit des crédits réservés), dans une transaction.</summary>
public sealed class SaveTailoredCvHandler(ITailoredCvRepository tailoredCvs, ICommandDispatcher commands)
    : ICommandHandler<SaveTailoredCvCommand, SaveTailoredCvResponse>
{
    public async Task<SaveTailoredCvResponse> Handle(SaveTailoredCvCommand command, CancellationToken cancellationToken)
    {
        var cv = await tailoredCvs.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        cv.Fill(command.Content);
        await tailoredCvs.Save(cv, cancellationToken);
        await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken);
        return new SaveTailoredCvResponse(cv.Id);
    }
}