using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveCvDraft;

/// <summary>Le dernier enregistrement gagne : le brouillon est un espace de travail, relu à chaque reprise.</summary>
public sealed class SaveCvDraftHandler(ICvDraftRepository drafts, TimeProvider clock) : ICommandHandler<SaveCvDraftCommand, SaveCvDraftResponse>
{
    public async Task<SaveCvDraftResponse> Handle(SaveCvDraftCommand command, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var draft = await drafts.Find(command.UserId, cancellationToken);
        if (draft is null)
        {
            draft = CvDraft.Start(command.UserId, command.Document, command.Step, now);
        }
        else
        {
            draft.Save(command.Document, command.Step, now);
        }

        await drafts.Save(draft, cancellationToken);
        return new SaveCvDraftResponse(now);
    }
}