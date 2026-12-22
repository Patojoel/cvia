using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.StartCvImport;

/// <summary>UC-034 : type vérifié sur le contenu (R8), un seul CV global (R1), puis la tâche <c>cv.import</c> et ses 3 crédits réservés.</summary>
public sealed class StartCvImportHandler(IGlobalCvRepository globalCvs, ICommandDispatcher commands)
    : ICommandHandler<StartCvImportCommand, StartCvImportResponse>
{
    public const int Credits = 3;

    public async Task<StartCvImportResponse> Handle(StartCvImportCommand command, CancellationToken cancellationToken)
    {
        var contentType = CvFiles.DocumentType(command.Content);
        if (await globalCvs.Exists(command.UserId, cancellationToken))
        {
            throw new GlobalCvExists();
        }

        var job = await commands.Send(
            new RequestAiJobCommand(command.UserId, AiJobKinds.CvImport, Credits, command.IdempotencyKey, new AiJobInput(contentType, command.Content)),
            cancellationToken);
        return new StartCvImportResponse(job.JobId);
    }
}