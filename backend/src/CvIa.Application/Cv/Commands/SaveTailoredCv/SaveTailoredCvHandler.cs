using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.SaveTailoredCv;

/// <summary>
/// Termine d'abord la tâche (débit du crédit réservé) : si elle avait déjà échoué, ses crédits sont rendus et rien n'est enregistré.
/// Le contenu et son score (UC-094) s'écrivent dans la même transaction.
/// </summary>
public sealed class SaveTailoredCvHandler(
    ITailoredCvRepository tailoredCvs, ICvAssessmentRepository<TailoredCvScore> assessments, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<SaveTailoredCvCommand, SaveTailoredCvResponse>
{
    public async Task<SaveTailoredCvResponse> Handle(SaveTailoredCvCommand command, CancellationToken cancellationToken)
    {
        var cv = await tailoredCvs.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        if (!(await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken)).IsCompleted)
        {
            return new SaveTailoredCvResponse(cv.Id);
        }

        cv.Fill(command.Content);
        await tailoredCvs.Save(cv, cancellationToken);
        if (command.Score is { } score)
        {
            var assessment = new CvAssessment<TailoredCvScore>(cv.Id, command.UserId);
            assessment.Fill(score.SourceHash, score.Value, clock.GetUtcNow());
            await assessments.Save(assessment, cancellationToken);
        }

        return new SaveTailoredCvResponse(cv.Id);
    }
}