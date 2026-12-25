using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveJobChoices;

/// <summary>Deux candidats du même métier en même temps : une seule réponse reste, sans erreur.</summary>
public sealed class SaveJobChoicesHandler(IJobChoicesRepository choices) : ICommandHandler<SaveJobChoicesCommand, SaveJobChoicesResponse>
{
    public async Task<SaveJobChoicesResponse> Handle(SaveJobChoicesCommand command, CancellationToken cancellationToken)
    {
        await choices.Keep(command.Subject, command.Choices, cancellationToken);
        return new SaveJobChoicesResponse(command.Subject.Key);
    }
}