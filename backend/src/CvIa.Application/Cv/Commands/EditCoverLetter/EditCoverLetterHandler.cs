using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.Cv.Commands.EditCoverLetter;

public sealed class EditCoverLetterHandler(ICoverLetterRepository letters, TimeProvider clock)
    : ICommandHandler<EditCoverLetterCommand, EditCoverLetterResponse>
{
    public async Task<EditCoverLetterResponse> Handle(EditCoverLetterCommand command, CancellationToken cancellationToken)
    {
        var letter = await letters.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new CoverLetterNotFound();
        if (letter.Version != command.Version)
        {
            throw new ConcurrencyConflictError();
        }

        letter.Edit(command.Body, clock.GetUtcNow());
        await letters.Save(letter, cancellationToken);
        return new EditCoverLetterResponse(letter.Id, letter.Version + 1);
    }
}