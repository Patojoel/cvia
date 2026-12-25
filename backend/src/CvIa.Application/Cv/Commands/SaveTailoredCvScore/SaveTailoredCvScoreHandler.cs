using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.SaveTailoredCvScore;

/// <summary>Garde le score et termine la tâche. Le CV a changé pendant le calcul : ses deux nombres restent « à venir », l'écran redemandera.</summary>
public sealed class SaveTailoredCvScoreHandler(
    ITailoredCvRepository tailoredCvs, ICvAssessmentRepository<TailoredCvScore> assessments, IQueryDispatcher queries, ICommandDispatcher commands,
    TimeProvider clock) : ICommandHandler<SaveTailoredCvScoreCommand, SaveTailoredCvScoreResponse>
{
    public async Task<SaveTailoredCvScoreResponse> Handle(SaveTailoredCvScoreCommand command, CancellationToken cancellationToken)
    {
        var cv = await tailoredCvs.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        var sheet = await OfferSheets.SheetOf(queries, command.UserId, cv.OfferId, cancellationToken);
        var assessment = await assessments.FindOfOwner(command.UserId, cv.Id, cancellationToken) ?? new CvAssessment<TailoredCvScore>(cv.Id, command.UserId);
        assessment.Fill(command.Score.SourceHash, command.Score.Value, clock.GetUtcNow());
        await assessments.Save(assessment, cancellationToken);
        if (cv.Content is { } content && CvSourceHash.OfTailoredCv(sheet, content.Document) == command.Score.SourceHash)
        {
            await tailoredCvs.SaveScores(cv, command.Score.Value.Before?.Value(), command.Score.Value.After.Value(), cancellationToken);
        }

        await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken);
        return new SaveTailoredCvScoreResponse(cv.Id);
    }
}