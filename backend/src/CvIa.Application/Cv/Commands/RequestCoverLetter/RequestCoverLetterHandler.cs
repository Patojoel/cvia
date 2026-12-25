using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Cv.Jobs;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.RequestCoverLetter;

/// <summary>
/// UC-062 : le CV adapté doit être prêt (404, 422) et le ton connu (R3) ; réserve 2 crédits (R2) et lance la tâche <c>cv.letter</c>. Une
/// lettre existante est réécrite (R4) : son texte reste jusqu'à la fin de la nouvelle écriture.
/// </summary>
public sealed class RequestCoverLetterHandler(
    ITailoredCvRepository tailoredCvs, ICoverLetterRepository letters, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<RequestCoverLetterCommand, RequestCoverLetterResponse>
{
    public async Task<RequestCoverLetterResponse> Handle(RequestCoverLetterCommand command, CancellationToken cancellationToken)
    {
        var cv = await tailoredCvs.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        _ = cv.Content ?? throw new TailoredCvNotReady();
        _ = cv.OfferId ?? throw new TailoredCvWithoutOffer();
        var tone = CoverLetterRules.Tone(command.Tone);

        var job = await commands.Send(
            RequestOf(command.UserId, cv.Id, tone, CoverLetterRules.Credits, command.IdempotencyKey), cancellationToken);
        var letter = await letters.FindOfOwner(command.UserId, cv.Id, cancellationToken);
        if (letter is null)
        {
            letter = CoverLetter.Request(cv.Id, command.UserId, job.JobId, tone, clock.GetUtcNow());
        }
        else if (letter.JobId != job.JobId)
        {
            letter.Rewrite(job.JobId, tone, clock.GetUtcNow());
        }

        await letters.Save(letter, cancellationToken);
        return new RequestCoverLetterResponse(cv.Id, job.JobId, CoverLetterRules.Credits);
    }

    /// <summary>La tâche d'écriture, seule (2 crédits) ou avec le CV adapté (1 crédit, R2).</summary>
    public static RequestAiJobCommand RequestOf(Guid userId, Guid tailoredCvId, string tone, int credits, string idempotencyKey) =>
        new(
            userId,
            AiJobKinds.CvLetter,
            credits,
            idempotencyKey,
            new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(new CoverLetterInput(tailoredCvId, tone), CoverLetterInput.Json)));
}