using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Commands.SaveGlobalCvScore;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Jobs;

/// <summary>UC-095 : fait relire le CV global du moment, puis compte (<see cref="CvQualityScoring"/>).</summary>
public sealed class GlobalCvScoreExecutor(
    IGlobalCvRepository globalCvs, ICvAssessmentRepository<CvQuality> assessments, ICvAssistant assistant, ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.CvScoreGlobal;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var cv = await globalCvs.FindOfOwner(job.UserId, cancellationToken) ?? throw new GlobalCvNotFound();
        var hash = CvSourceHash.OfGlobalCv(cv.Document);
        if ((await assessments.FindOfOwner(job.UserId, cv.Id, cancellationToken))?.IsReadyFor(hash) == true)
        {
            // Demandé deux fois pendant des modifications : une tâche précédente a déjà noté ce texte.
            await commands.Send(new CompleteAiJobCommand(job.UserId, job.Id), cancellationToken);
            return;
        }

        var quality = CvQualityScoring.Rate(cv.Document, await assistant.Review(cv.Document, cancellationToken));
        await commands.Send(
            new SaveGlobalCvScoreCommand(job.UserId, cv.Id, job.Id, new Assessed<CvQuality>(hash, quality)), cancellationToken);
    }
}