using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Commands.CreateGlobalCvFromDraft;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;

namespace CvIa.Application.Cv.Jobs;

/// <summary>UC-031 : met en forme les réponses copiées au clic sur « Créer mon CV », puis crée le CV global.</summary>
public sealed class CvComposeExecutor(ICvAssistant assistant, ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.CvCompose;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var answers = CvDocumentJson.Deserialize(input.Content);
        var document = await assistant.Compose(answers, cancellationToken);
        await commands.Send(new CreateGlobalCvFromDraftCommand(job.UserId, job.Id, document), cancellationToken);
    }
}