using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Commands.SaveOfferComparison;
using CvIa.Application.Cv.Ports;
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

/// <summary>UC-068 : fait comparer l'offre au CV global du moment, garde ce qui est prouvé (<see cref="OfferComparisonRules"/>), enregistre.</summary>
public sealed class OfferCompareExecutor(IGlobalCvRepository cvs, ICvAssistant assistant, IQueryDispatcher queries, ICommandDispatcher commands)
    : IAiJobExecutor
{
    public string Kind => AiJobKinds.OfferCompare;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<OfferCompareInput>(input.Content, OfferCompareInput.Json) ?? throw new AiOutputRejected();
        var sheet = await TailoredCvScores.SheetOf(queries, job.UserId, request.OfferId, cancellationToken);
        var cv = await cvs.FindOfOwner(job.UserId, cancellationToken) ?? throw new GlobalCvNotFound();
        var proposals = await assistant.Compare(
            cv.Document,
            new CvTailorRequest(sheet.Title, sheet.Company, sheet.Missions, sheet.Skills, sheet.Education, sheet.Experience, request.Language)
            {
                CvLanguage = CvLanguages.Of(cv.Document, request.Language),
            },
            cancellationToken);
        var demands = OfferComparisonRules.Keep(proposals, cv.Document);
        if (demands.Count == 0)
        {
            throw new AiOutputRejected();
        }

        await commands.Send(new SaveOfferComparisonCommand(job.UserId, request.OfferId, job.Id, demands), cancellationToken);
    }
}