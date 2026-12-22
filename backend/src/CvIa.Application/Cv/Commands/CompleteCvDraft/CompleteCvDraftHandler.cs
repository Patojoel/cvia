using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.CompleteCvDraft;

/// <summary>
/// UC-031 : un CV global existe déjà, refus (R1) ; sans nom, refus. Sinon la tâche <c>cv.compose</c> part avec une copie du brouillon,
/// ses 3 crédits réservés (R4) ; solde trop bas : <c>INSUFFICIENT_CREDITS</c> et le brouillon reste (R7).
/// </summary>
public sealed class CompleteCvDraftHandler(IGlobalCvRepository globalCvs, ICvDraftRepository drafts, ICommandDispatcher commands)
    : ICommandHandler<CompleteCvDraftCommand, CompleteCvDraftResponse>
{
    public const int Credits = 3;

    public async Task<CompleteCvDraftResponse> Handle(CompleteCvDraftCommand command, CancellationToken cancellationToken)
    {
        if (await globalCvs.Exists(command.UserId, cancellationToken))
        {
            throw new GlobalCvExists();
        }

        var draft = await drafts.Find(command.UserId, cancellationToken);
        if (draft is null || string.IsNullOrWhiteSpace(draft.Document.Identity.FullName))
        {
            throw new CvDraftIncomplete();
        }

        var input = new AiJobInput("application/json", CvDocumentJson.SerializeToUtf8(draft.Document));
        var job = await commands.Send(
            new RequestAiJobCommand(command.UserId, AiJobKinds.CvCompose, Credits, command.IdempotencyKey, input), cancellationToken);
        return new CompleteCvDraftResponse(job.JobId);
    }
}