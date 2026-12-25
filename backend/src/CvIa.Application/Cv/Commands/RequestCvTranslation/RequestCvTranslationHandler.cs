using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Cv.Jobs;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.RequestCvTranslation;

/// <summary>
/// UC-097 : le CV à traduire doit être au compte (404), prêt (422) et dans l'autre langue (422) ; réserve 2 crédits (R1), lance la tâche
/// <c>cv.translate</c> et enregistre la traduction en préparation. Le même id renvoie la même traduction.
/// </summary>
public sealed class RequestCvTranslationHandler(
    ITailoredCvRepository tailoredCvs, IGlobalCvRepository globalCvs, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<RequestCvTranslationCommand, RequestCvTranslationResponse>
{
    public async Task<RequestCvTranslationResponse> Handle(RequestCvTranslationCommand command, CancellationToken cancellationToken)
    {
        if (await tailoredCvs.FindOfOwner(command.UserId, command.TranslationId, cancellationToken) is { JobId: { } existingJob } existing)
        {
            return new RequestCvTranslationResponse(existing.Id, existingJob, CvTranslationRules.Credits);
        }

        var source = command.SourceCvId is { } sourceId
            ? await tailoredCvs.FindOfOwner(command.UserId, sourceId, cancellationToken) ?? throw new TailoredCvNotFound()
            : null;
        var document = source is null
            ? (await globalCvs.FindOfOwner(command.UserId, cancellationToken) ?? throw new GlobalCvNotFound()).Document
            : (source.Content ?? throw new TailoredCvNotReady()).Document;
        var language = CvTranslationRules.CheckLanguage(source?.Content?.Language ?? CvLanguages.Of(document, ""), command.Language);

        var input = new CvTranslateInput(command.TranslationId, command.SourceCvId, language);
        var job = await commands.Send(
            new RequestAiJobCommand(
                command.UserId,
                AiJobKinds.CvTranslate,
                CvTranslationRules.Credits,
                command.IdempotencyKey,
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(input, CvTranslateInput.Json))),
            cancellationToken);
        var translation = TailoredCv.Translate(
            command.TranslationId, command.UserId, job.JobId, source, document.Identity.Headline, language, clock.GetUtcNow());
        await tailoredCvs.Save(translation, cancellationToken);
        return new RequestCvTranslationResponse(translation.Id, job.JobId, CvTranslationRules.Credits);
    }
}