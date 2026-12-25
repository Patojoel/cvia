using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Commands.SaveOfferComparison;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Jobs;

/// <summary>Ce que la tâche de comparaison garde de la demande.</summary>
public sealed record OfferCompareInput(Guid OfferId, string Language, string SourceHash)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}

/// <summary>UC-068, UC-094 : note le CV global du moment sur la grille de l'offre, avec une question pour ce qui manque, puis enregistre.</summary>
public sealed class OfferCompareExecutor(IGlobalCvRepository cvs, OfferScorer scorer, IQueryDispatcher queries, ICommandDispatcher commands)
    : IAiJobExecutor
{
    public string Kind => AiJobKinds.OfferCompare;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<OfferCompareInput>(input.Content, OfferCompareInput.Json) ?? throw new AiOutputRejected();
        var sheet = await OfferSheets.SheetOf(queries, job.UserId, request.OfferId, cancellationToken);
        var cv = await cvs.FindOfOwner(job.UserId, cancellationToken) ?? throw new GlobalCvNotFound();
        var grid = await scorer.GridOf(job.UserId, request.OfferId, sheet, CvLanguages.Of(cv.Document, request.Language), cancellationToken);
        var score = await scorer.Score(grid, sheet, cv.Document, request.Language, before: null, cancellationToken);
        await commands.Send(new SaveOfferComparisonCommand(job.UserId, request.OfferId, job.Id, score), cancellationToken);
    }
}