using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Cv.Jobs;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.Cv.Commands.RequestTailoredCvFromDraft;

/// <summary>
/// UC-063 : un CV global existe déjà (422 <c>GLOBAL_CV_EXISTS</c>, l'écran propose UC-060) ; sans nom dans les réponses, refus ; l'offre doit
/// être prête. Réserve 4 crédits (R4), lance la tâche <c>cv.compose_tailor</c> avec une copie des réponses et enregistre le CV adapté en
/// génération. Le même id renvoie le même CV.
/// </summary>
public sealed class RequestTailoredCvFromDraftHandler(
    ITailoredCvRepository tailoredCvs, IGlobalCvRepository globalCvs, ICvDraftRepository drafts, IQueryDispatcher queries,
    ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<RequestTailoredCvFromDraftCommand, RequestTailoredCvFromDraftResponse>
{
    public const int Credits = 4;

    public async Task<RequestTailoredCvFromDraftResponse> Handle(RequestTailoredCvFromDraftCommand command, CancellationToken cancellationToken)
    {
        if (await tailoredCvs.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) is { JobId: { } existingJob } existing)
        {
            return new RequestTailoredCvFromDraftResponse(existing.Id, existingJob, Credits);
        }

        if (await globalCvs.Exists(command.UserId, cancellationToken))
        {
            throw new GlobalCvExists();
        }

        var language = TailoredCvRules.Language(command.Language);
        var draft = await drafts.Find(command.UserId, cancellationToken);
        if (draft is null || string.IsNullOrWhiteSpace(draft.Document.Identity.FullName))
        {
            throw new CvDraftIncomplete();
        }

        var sheet = await TailoredCvScores.SheetOf(queries, command.UserId, command.OfferId, cancellationToken);
        var input = new CvComposeTailorInput(command.TailoredCvId, command.OfferId, language, draft.Document);
        var job = await commands.Send(
            new RequestAiJobCommand(
                command.UserId,
                AiJobKinds.CvComposeTailor,
                Credits,
                command.IdempotencyKey,
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(input, CvComposeTailorInput.Json))),
            cancellationToken);
        var cv = TailoredCv.Request(
            command.TailoredCvId, command.UserId, command.OfferId, job.JobId, JobOfferSheetRules.TitleOf(sheet), clock.GetUtcNow());
        await tailoredCvs.Save(cv, cancellationToken);
        return new RequestTailoredCvFromDraftResponse(cv.Id, job.JobId, Credits);
    }
}