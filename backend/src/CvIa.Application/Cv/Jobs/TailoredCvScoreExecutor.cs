using System.Text.Json;

using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Commands.SaveTailoredCvScore;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Jobs;

/// <summary>
/// UC-094 : note le CV adapté du moment. Le score « avant » se garde d'un calcul à l'autre ; un ancien CV adapté le reçoit de son CV d'origine. Une
/// demande garde son niveau tant que la ligne qui la prouvait est toujours là (R7).
/// </summary>
public sealed class TailoredCvScoreExecutor(
    ITailoredCvRepository tailoredCvs, ICvAssessmentRepository<TailoredCvScore> assessments, OfferScorer scorer, IQueryDispatcher queries,
    ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.CvScoreTailored;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<CvScoreInput>(input.Content, CvScoreInput.Json) ?? throw new AiOutputRejected();
        var cv = await tailoredCvs.FindOfOwner(job.UserId, request.CvId, cancellationToken) ?? throw new TailoredCvNotFound();
        var content = cv.Content ?? throw new TailoredCvNotReady();
        var offerId = cv.OfferId ?? throw new TailoredCvWithoutOffer();
        var sheet = await OfferSheets.SheetOf(queries, job.UserId, offerId, cancellationToken);
        var known = await assessments.FindOfOwner(job.UserId, cv.Id, cancellationToken);
        var hash = CvSourceHash.OfTailoredCv(sheet, content.Document);
        if (known?.IsReadyFor(hash) == true)
        {
            // Demandé deux fois pendant des modifications : une tâche précédente a déjà noté ce texte.
            await commands.Send(new CompleteAiJobCommand(job.UserId, job.Id), cancellationToken);
            return;
        }

        var original = content.Source?.Original;
        var grid = await scorer.GridOf(
            job.UserId, offerId, sheet, CvLanguages.Of(original ?? content.Document, sheet.Language), cancellationToken);

        // Une fiche corrigée donne une autre grille : le score « avant » se recalcule avec elle.
        var labels = grid.Demands.Select(demand => demand.Label).ToList();
        var before = known?.Result?.Value.Before is { } kept && kept.Demands.Select(demand => demand.Label).SequenceEqual(labels) ? kept
            : original is null ? null
            : await scorer.Score(grid, sheet, original, questionsIn: null, before: null, cancellationToken);
        var after = await scorer.Score(
            grid, sheet, content.Document, questionsIn: null, OfferScoring.StillTrue(known?.Result?.Value.After, content.Document), cancellationToken);
        await commands.Send(
            new SaveTailoredCvScoreCommand(
                job.UserId, cv.Id, job.Id, new Assessed<TailoredCvScore>(hash, new TailoredCvScore(before, after))),
            cancellationToken);
    }
}