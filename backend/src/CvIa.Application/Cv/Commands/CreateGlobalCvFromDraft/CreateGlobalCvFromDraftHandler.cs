using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.CreateGlobalCvFromDraft;

/// <summary>
/// Termine la tâche (débit des 3 crédits), crée le CV global (R1) et efface le brouillon, dans une transaction. Une tâche déjà en échec a
/// rendu ses crédits : rien n'est créé.
/// </summary>
public sealed class CreateGlobalCvFromDraftHandler(
    IGlobalCvRepository globalCvs, ICvDraftRepository drafts, ICommandDispatcher commands, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<CreateGlobalCvFromDraftCommand, CreateGlobalCvFromDraftResponse>
{
    public async Task<CreateGlobalCvFromDraftResponse> Handle(CreateGlobalCvFromDraftCommand command, CancellationToken cancellationToken)
    {
        if (await globalCvs.Exists(command.UserId, cancellationToken))
        {
            throw new GlobalCvExists();
        }

        if (command.JobId is { } jobId
            && !(await commands.Send(new CompleteAiJobCommand(command.UserId, jobId), cancellationToken)).IsCompleted)
        {
            return new CreateGlobalCvFromDraftResponse(null);
        }

        var cv = GlobalCv.Create(ids.NewId(), command.UserId, command.Document, clock.GetUtcNow());
        await globalCvs.Save(cv, cancellationToken);
        await drafts.Delete(command.UserId, cancellationToken);

        return new CreateGlobalCvFromDraftResponse(cv.Id);
    }
}