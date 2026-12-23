using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Cv.Commands.RequestCoverLetter;
using CvIa.Application.Cv.Jobs;
using CvIa.Application.JobOffers.Queries.GetMyJobOffer;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Application.Cv.Commands.RequestTailoredCv;

/// <summary>
/// UC-060 : l'offre doit être prête (404, 422), le CV global présent (404) ; réserve 3 crédits (R1, 422 <c>INSUFFICIENT_CREDITS</c>), lance
/// la tâche <c>cv.tailor</c> et enregistre le CV adapté en génération, titré « Poste · Entreprise » (R9). Le même id renvoie le même CV.
/// </summary>
public sealed class RequestTailoredCvHandler(
    ITailoredCvRepository tailoredCvs,
    IGlobalCvRepository globalCvs,
    ICoverLetterRepository letters,
    IQueryDispatcher queries,
    ICommandDispatcher commands,
    TimeProvider clock)
    : ICommandHandler<RequestTailoredCvCommand, RequestTailoredCvResponse>
{
    public async Task<RequestTailoredCvResponse> Handle(RequestTailoredCvCommand command, CancellationToken cancellationToken)
    {
        if (await tailoredCvs.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) is { JobId: { } existingJob } existing)
        {
            return new RequestTailoredCvResponse(existing.Id, existingJob, TailoredCvRules.Credits);
        }

        var language = TailoredCvRules.Language(command.Language);
        var letterTone = command.LetterTone is null ? null : CoverLetterRules.Tone(command.LetterTone);
        var offer = await queries.Send(new GetMyJobOfferQuery(command.UserId, command.OfferId), cancellationToken);
        var sheet = offer.Sheet ?? throw new JobOfferNotReady();
        _ = await globalCvs.FindOfOwner(command.UserId, cancellationToken) ?? throw new GlobalCvNotFound();

        var input = new CvTailorInput(command.TailoredCvId, command.OfferId, language);
        var job = await commands.Send(
            new RequestAiJobCommand(
                command.UserId,
                AiJobKinds.CvTailor,
                TailoredCvRules.Credits,
                command.IdempotencyKey,
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(input, CvTailorInput.Json))),
            cancellationToken);
        var cv = TailoredCv.Request(
            command.TailoredCvId, command.UserId, command.OfferId, job.JobId, JobOfferSheetRules.TitleOf(sheet), clock.GetUtcNow());
        await tailoredCvs.Save(cv, cancellationToken);
        if (letterTone is null)
        {
            return new RequestTailoredCvResponse(cv.Id, job.JobId, TailoredCvRules.Credits);
        }

        // UC-062 R2, R9 : une seconde tâche (1 crédit) qui attend le CV ; si le CV échoue, elle échoue aussi et tout est rendu.
        var letterJob = await commands.Send(
            RequestCoverLetterHandler.RequestOf(command.UserId, cv.Id, letterTone, CoverLetterRules.BundleCredits, command.IdempotencyKey + ":letter"),
            cancellationToken);
        await letters.Save(CoverLetter.Request(cv.Id, command.UserId, letterJob.JobId, letterTone, clock.GetUtcNow()), cancellationToken);
        return new RequestTailoredCvResponse(cv.Id, job.JobId, TailoredCvRules.Credits + CoverLetterRules.BundleCredits);
    }
}