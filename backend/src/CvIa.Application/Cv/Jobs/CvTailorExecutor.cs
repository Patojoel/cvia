using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Commands.SaveTailoredCv;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Jobs;

/// <summary>Ce que la tâche de génération garde de la demande.</summary>
public sealed record CvTailorInput(Guid TailoredCvId, Guid OfferId, string Language)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}

/// <summary>
/// UC-060 : lit le CV global du moment et la fiche de l'offre (corrigée par le candidat), le fait adapter (<see cref="CvTailoring"/>), puis
/// enregistre (débit). Une sortie qui invente : nouvelle tentative, puis remboursement. Plus de CV global ou d'offre : échec et remboursement.
/// </summary>
public sealed class CvTailorExecutor(IGlobalCvRepository cvs, CvTailoring tailoring, ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.CvTailor;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<CvTailorInput>(input.Content, CvTailorInput.Json) ?? throw new AiOutputRejected();
        var cv = await cvs.FindOfOwner(job.UserId, cancellationToken) ?? throw new GlobalCvNotFound();
        var result = await tailoring.Tailor(job.UserId, request.TailoredCvId, cv.Document, request.OfferId, request.Language, cancellationToken);
        await commands.Send(new SaveTailoredCvCommand(job.UserId, request.TailoredCvId, job.Id, result.Content, result.Score), cancellationToken);
    }
}