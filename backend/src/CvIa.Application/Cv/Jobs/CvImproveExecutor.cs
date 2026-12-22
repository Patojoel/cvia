using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Commands.SaveCvImprovement;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Jobs;

/// <summary>Ce que la tâche d'amélioration garde de la demande.</summary>
public sealed record CvImproveInput(IReadOnlyList<string> Sections, string Tone, string Instruction, string Language)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}

/// <summary>
/// UC-047 : fait proposer deux variantes par l'assistant, garde de chacune seulement le texte des sections demandées
/// (<see cref="CvImprovementRules.Keep"/>, R3), puis enregistre (débit). Aucune variante ne change rien : sortie refusée, nouvelle
/// tentative, puis remboursement. Plus de CV global : échec et remboursement.
/// </summary>
public sealed class CvImproveExecutor(IGlobalCvRepository cvs, ICvAssistant assistant, ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.CvImprove;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<CvImproveInput>(input.Content, CvImproveInput.Json) ?? throw new AiOutputRejected();
        var cv = await cvs.FindOfOwner(job.UserId, cancellationToken) ?? throw new GlobalCvNotFound();
        var sections = CvImprovementRules.Parse(request.Sections);

        var proposals = await assistant.Improve(
            cv.Document, new CvImproveRequest(sections, request.Tone, request.Instruction, request.Language), cancellationToken);
        var kept = proposals.Take(CvImprovementRules.Variants)
            .Select(proposal => CvImprovementRules.Keep(cv.Document, proposal, sections))
            .Where(proposal => CvImprovementRules.Changes(cv.Document, proposal, sections))
            .ToList();
        if (kept.Count == 0)
        {
            throw new AiOutputRejected();
        }

        await commands.Send(new SaveCvImprovementCommand(job.UserId, job.Id, sections, kept), cancellationToken);
    }
}