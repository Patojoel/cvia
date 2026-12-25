using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv;
using CvIa.Application.Cv.Ports;
using CvIa.Application.JobApplications.Commands.SaveWrittenMessage;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobApplications.Errors;

namespace CvIa.Application.JobApplications.Jobs;

/// <summary>Ce que la tâche garde de la demande ; sans <see cref="TailoredCvId"/>, le CV global.</summary>
public sealed record WrittenMessageInput(Guid MessageId, Guid? TailoredCvId, string Tone)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}

/// <summary>UC-098 : écrit le message à partir du CV et de la fiche de l'offre, dans la langue de l'offre, puis l'enregistre (débit).</summary>
public sealed class WrittenMessageExecutor(
    IWrittenMessageRepository messages, ICvAssistant assistant, IQueryDispatcher queries, ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.ApplicationMessage;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<WrittenMessageInput>(input.Content, WrittenMessageInput.Json) ?? throw new AiOutputRejected();
        var message = await messages.FindOfOwner(job.UserId, request.MessageId, cancellationToken) ?? throw new WrittenMessageNotFound();
        var source = await ApplicationSource.Load(queries, job.UserId, message.OfferId, request.TailoredCvId, cancellationToken);
        var sheet = source.Sheet;
        var facts = new WrittenMessageFacts(OfferFacts.OfCv(source.Cv), OfferFacts.Mention(sheet), source.Facts);
        var written = await assistant.Message(
            source.Cv,
            new CoverLetterRequest(
                source.Facts.OfferTitle, sheet.Company, sheet.Missions, EmployerTexts.ShownSkills(facts.Cv, sheet.Skills), request.Tone, sheet.Language),
            message.Channel == ApplicationChannel.Email,
            cancellationToken);
        await commands.Send(
            new SaveWrittenMessageCommand(job.UserId, message.Id, job.Id, WrittenMessageRules.Check(message.Channel, written.Subject, written.Body, facts)),
            cancellationToken);
    }
}