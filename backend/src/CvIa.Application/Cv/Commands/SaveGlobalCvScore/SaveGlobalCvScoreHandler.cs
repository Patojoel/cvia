using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.SaveGlobalCvScore;

/// <summary>Garde le score et termine la tâche. Un CV global supprimé entre-temps : rien n'est écrit, la tâche échoue.</summary>
public sealed class SaveGlobalCvScoreHandler(
    IGlobalCvRepository globalCvs, ICvAssessmentRepository<CvQuality> assessments, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<SaveGlobalCvScoreCommand, SaveGlobalCvScoreResponse>
{
    public async Task<SaveGlobalCvScoreResponse> Handle(SaveGlobalCvScoreCommand command, CancellationToken cancellationToken)
    {
        var cv = await globalCvs.FindOfOwner(command.UserId, cancellationToken);
        if (cv?.Id != command.GlobalCvId)
        {
            throw new GlobalCvNotFound();
        }

        var assessment = await assessments.FindOfOwner(command.UserId, cv.Id, cancellationToken) ?? new CvAssessment<CvQuality>(cv.Id, command.UserId);
        assessment.Fill(command.Score.SourceHash, command.Score.Value, clock.GetUtcNow());
        await assessments.Save(assessment, cancellationToken);
        await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken);
        return new SaveGlobalCvScoreResponse(cv.Id);
    }
}