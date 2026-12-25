using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Commands.SaveCoverLetter;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Jobs;

/// <summary>Ce que la tâche d'écriture garde de la demande.</summary>
public sealed record CoverLetterInput(Guid TailoredCvId, string Tone)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}

/// <summary>
/// UC-062 : écrit la lettre à partir du CV adapté prêt et de la fiche de l'offre (R1), dans la langue du CV (R5), puis l'enregistre
/// (débit). Demandée avec le CV (R2), elle attend sa génération ; si celle-ci échoue, la lettre échoue et son crédit est rendu (R9).
/// </summary>
public sealed class CoverLetterExecutor(
    ITailoredCvRepository tailoredCvs, IAiJobRepository jobs, ICvAssistant assistant, IQueryDispatcher queries, ICommandDispatcher commands)
    : IAiJobExecutor
{
    public string Kind => AiJobKinds.CvLetter;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<CoverLetterInput>(input.Content, CoverLetterInput.Json) ?? throw new AiOutputRejected();
        var cv = await tailoredCvs.FindOfOwner(job.UserId, request.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        if (cv.Content is not { } content)
        {
            var generation = cv.JobId is { } generationId ? await jobs.Find(job.UserId, generationId, cancellationToken) : null;
            throw generation?.Status == AiJobStatus.Pending ? new AiJobDeferredException() : new TailoredCvNotReady();
        }

        var sheet = await OfferSheets.SheetOf(queries, job.UserId, cv.OfferId, cancellationToken);
        var facts = OfferFacts.OfCv(content.Document);
        var written = await assistant.Letter(
            content.Document,
            new CoverLetterRequest(
                EmployerTexts.Title(sheet.Title), sheet.Company, sheet.Missions, EmployerTexts.ShownSkills(facts, sheet.Skills), request.Tone, content.Language),
            cancellationToken);
        var body = CoverLetterRules.Check(written, facts, OfferFacts.Mention(sheet));
        await commands.Send(new SaveCoverLetterCommand(job.UserId, cv.Id, job.Id, body), cancellationToken);
    }
}