using CvIa.Application.Ai.Ports;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Ai.Commands.RecordAiCall;

public sealed class RecordAiCallHandler(
    IAiCallRepository calls, IAiModelPrices prices, IQueryDispatcher queries, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<RecordAiCallCommand, RecordAiCallResponse>
{
    public async Task<RecordAiCallResponse> Handle(RecordAiCallCommand command, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var call = AiCall.Record(
            ids.NewId(), await Account(command.UserId, command.CountryCode, cancellationToken), command.JobId, now, command.Call,
            await prices.At(command.Call.Model, now, cancellationToken));
        await calls.Add(call, cancellationToken);
        return new RecordAiCallResponse(call.Id, IsRecorded: true);
    }

    private async Task<AiCallAccount> Account(Guid? userId, string? countryCode, CancellationToken cancellationToken)
    {
        if (userId is not { } id)
        {
            return AiCallAccount.Unknown with { CountryCode = countryCode };
        }

        try
        {
            var me = await queries.Send(new GetMeQuery(id), cancellationToken);
            return new AiCallAccount(id, me.CountryCode, me.UiLanguage);
        }
        catch (UserNotFound)
        {
            // Compte effacé entre l'appel et son inscription : le coût reste, sans lien avec une personne (R5).
            return AiCallAccount.Unknown;
        }
    }
}