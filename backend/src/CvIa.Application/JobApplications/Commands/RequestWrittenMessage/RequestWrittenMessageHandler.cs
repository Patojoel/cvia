using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.JobApplications.Jobs;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.JobApplications;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.JobApplications.Commands.RequestWrittenMessage;

/// <summary>
/// UC-098 : l'offre et le CV doivent être au compte et prêts (404, 422), le ton connu ; réserve 1 crédit (R1) et lance la tâche
/// <c>application.message</c>. Le même id renvoie le même message.
/// </summary>
public sealed class RequestWrittenMessageHandler(IWrittenMessageRepository messages, IQueryDispatcher queries, ICommandDispatcher commands)
    : ICommandHandler<RequestWrittenMessageCommand, RequestWrittenMessageResponse>
{
    public async Task<RequestWrittenMessageResponse> Handle(RequestWrittenMessageCommand command, CancellationToken cancellationToken)
    {
        if (await messages.FindOfOwner(command.UserId, command.MessageId, cancellationToken) is { } existing)
        {
            return existing.OfferId == command.OfferId && existing.Channel == ApplicationChannels.Parse(command.Channel)
                ? new RequestWrittenMessageResponse(existing.Id, existing.JobId, WrittenMessageRules.Credits)
                : throw new UniqueConstraintConflict();
        }

        var tone = CoverLetterRules.Tone(command.Tone);
        var source = await ApplicationSource.Load(queries, command.UserId, command.OfferId, command.TailoredCvId, cancellationToken);
        var input = new WrittenMessageInput(command.MessageId, command.TailoredCvId, tone);
        var job = await commands.Send(
            new RequestAiJobCommand(
                command.UserId,
                AiJobKinds.ApplicationMessage,
                WrittenMessageRules.Credits,
                command.IdempotencyKey,
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(input, WrittenMessageInput.Json))),
            cancellationToken);
        var message = WrittenMessage.Request(
            command.MessageId, command.UserId, source.OfferId, ApplicationChannels.Parse(command.Channel), job.JobId);
        await messages.Save(message, cancellationToken);
        return new RequestWrittenMessageResponse(message.Id, job.JobId, WrittenMessageRules.Credits);
    }
}