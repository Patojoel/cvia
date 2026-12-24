using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Commands.CreateGlobalCvFromDraft;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Jobs;

/// <summary>UC-031 : met en forme les réponses copiées au clic sur « Créer mon CV », puis crée le CV global.</summary>
public sealed class CvComposeExecutor(ICvAssistant assistant, IGlobalCvRepository globalCvs, ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.CvCompose;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        // Un CV créé à la main entre-temps (UC-038) : inutile de payer l'IA, les crédits sont rendus.
        if (await globalCvs.Exists(job.UserId, cancellationToken))
        {
            throw new GlobalCvExists();
        }

        var answers = CvDocumentJson.Deserialize(input.Content);
        var document = await assistant.Compose(answers, cancellationToken);
        await commands.Send(new CreateGlobalCvFromDraftCommand(job.UserId, job.Id, document), cancellationToken);
    }
}