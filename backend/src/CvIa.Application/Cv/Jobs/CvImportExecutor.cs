using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Commands.SaveCvImport;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;

namespace CvIa.Application.Cv.Jobs;

/// <summary>UC-034 : extrait le texte (ou garde l'image), le fait ranger par l'assistant, puis enregistre l'import.</summary>
public sealed class CvImportExecutor(ICvFileReader files, ICvAssistant assistant, ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.CvImport;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var document = await assistant.Read(files.Read(input), cancellationToken);
        await commands.Send(new SaveCvImportCommand(job.UserId, job.Id, document), cancellationToken);
    }
}