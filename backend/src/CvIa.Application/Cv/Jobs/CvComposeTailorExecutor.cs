using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Commands.CreateGlobalCvFromDraft;
using CvIa.Application.Cv.Commands.SaveTailoredCv;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Jobs;

/// <summary>Ce que la tâche « CV depuis une offre » garde : les réponses ciblées copiées au clic, l'offre, la langue et l'id du CV adapté.</summary>
public sealed record CvComposeTailorInput(Guid TailoredCvId, Guid OfferId, string Language, CvDocument Answers)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}

/// <summary>
/// UC-063 R4, R5 : met en forme les réponses et enregistre le CV global (sans débit), puis l'adapte à l'offre et enregistre le CV adapté
/// (débit des 4 crédits). Une nouvelle tentative repart du CV global déjà enregistré ; un échec final rend les 4 crédits, le CV global reste.
/// </summary>
public sealed class CvComposeTailorExecutor(
    IGlobalCvRepository cvs, ITailoredCvRepository tailoredCvs, ICvAssistant assistant, CvTailoring tailoring, IQueryDispatcher queries,
    ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.CvComposeTailor;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<CvComposeTailorInput>(input.Content, CvComposeTailorInput.Json) ?? throw new AiOutputRejected();
        // Le CV adapté et l'offre prête se vérifient avant de composer : un refus ici ne laisse aucun CV global gratuit.
        _ = await tailoredCvs.FindOfOwner(job.UserId, request.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        _ = await OfferSheets.SheetOf(queries, job.UserId, request.OfferId, cancellationToken);
        var global = (await cvs.FindOfOwner(job.UserId, cancellationToken))?.Document;
        if (global is null)
        {
            global = CvDocumentRules.Validate(await assistant.Compose(request.Answers, cancellationToken));
            await commands.Send(new CreateGlobalCvFromDraftCommand(job.UserId, JobId: null, global), cancellationToken);
        }

        var result = await tailoring.Tailor(job.UserId, request.TailoredCvId, global, request.OfferId, request.Language, cancellationToken);
        await commands.Send(new SaveTailoredCvCommand(job.UserId, request.TailoredCvId, job.Id, result.Content, result.Score), cancellationToken);
    }
}