using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Cv.Jobs;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.RequestCvImprovement;

/// <summary>
/// UC-047 : vérifie le CV global (404), les sections (améliorables et remplies), puis demande la tâche <c>cv.improve</c> avec ses crédits
/// réservés (R7, R8). Le CV n'est pas copié dans l'entrée : l'exécuteur lit le CV du moment.
/// </summary>
public sealed class RequestCvImprovementHandler(IGlobalCvRepository cvs, ITailoredCvRepository tailoredCvs, ICommandDispatcher commands)
    : ICommandHandler<RequestCvImprovementCommand, RequestCvImprovementResponse>
{
    public async Task<RequestCvImprovementResponse> Handle(RequestCvImprovementCommand command, CancellationToken cancellationToken)
    {
        var document = command.TailoredCvId is { } tailoredCvId
            ? ((await tailoredCvs.FindOfOwner(command.UserId, tailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound()).Content
                ?? throw new TailoredCvNotReady()).Document
            : (await cvs.FindOfOwner(command.UserId, cancellationToken) ?? throw new GlobalCvNotFound()).Document;
        var sections = CvImprovementRules.Parse(command.Sections);
        CvImprovementRules.CheckFilled(document, sections);

        var credits = command.TailoredCvId is null ? CvImprovementRules.Credits(sections) : CvImprovementRules.TailoredCredits;
        var input = new CvImproveInput(
            sections.Select(CvImprovementRules.Code).ToList(), command.Tone, command.Instruction.Trim(), command.Language, command.TailoredCvId);
        var job = await commands.Send(
            new RequestAiJobCommand(
                command.UserId,
                AiJobKinds.CvImprove,
                credits,
                command.IdempotencyKey,
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(input, CvImproveInput.Json))),
            cancellationToken);
        return new RequestCvImprovementResponse(job.JobId, credits);
    }
}