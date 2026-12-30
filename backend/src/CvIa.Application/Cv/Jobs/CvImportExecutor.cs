using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Commands.SaveCvImport;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Jobs;

/// <summary>UC-034 : extrait le texte (ou garde l'image), le fait ranger par l'assistant, puis enregistre l'import.</summary>
public sealed class CvImportExecutor(ICvFileReader files, ICvAssistant assistant, ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.CvImport;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var source = files.Read(input);
        // UC-108 R8 : les liens viennent du texte du fichier, par une règle, jamais de l'assistant.
        var document = CvLinks.OfImport(await assistant.Read(source, cancellationToken), source.Text);
        await commands.Send(new SaveCvImportCommand(job.UserId, job.Id, document), cancellationToken);
    }
}