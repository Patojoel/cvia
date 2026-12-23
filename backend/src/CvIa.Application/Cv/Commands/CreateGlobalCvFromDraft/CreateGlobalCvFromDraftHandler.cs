using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.CreateGlobalCvFromDraft;

/// <summary>Crée le CV global (R1), efface le brouillon et termine la tâche (débit des 3 crédits), dans une transaction.</summary>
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

        var cv = GlobalCv.Create(ids.NewId(), command.UserId, command.Document, clock.GetUtcNow());
        await globalCvs.Save(cv, cancellationToken);
        await drafts.Delete(command.UserId, cancellationToken);
        if (command.JobId is { } jobId)
        {
            await commands.Send(new CompleteAiJobCommand(command.UserId, jobId), cancellationToken);
        }
        return new CreateGlobalCvFromDraftResponse(cv.Id);
    }
}