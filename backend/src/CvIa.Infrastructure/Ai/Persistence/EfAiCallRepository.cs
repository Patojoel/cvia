using CvIa.Application.Ai.Ports;
using CvIa.Domain.Ai;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Ai.Persistence;

internal sealed class EfAiCallRepository(CvIaDbContext db) : IAiCallRepository, IAiModelPrices
{
    public Task Add(AiCall call, CancellationToken cancellationToken)
    {
        db.AiCalls.Add(new AiCallRecord
        {
            Id = call.Id,
            UserId = call.Account.UserId,
            JobId = call.JobId,
            CountryCode = call.Account.CountryCode,
            UiLanguage = call.Account.UiLanguage,
            Action = call.Result.Action,
            CalledAt = call.CalledAt,
        });
        db.AiCallResults.Add(new AiCallResultRecord
        {
            CallId = call.Id,
            Model = call.Result.Model,
            PromptVersion = call.Result.PromptVersion,
            Outcome = call.Result.Outcome,
            InputTokens = (int?)call.Result.InputTokens,
            OutputTokens = (int?)call.Result.OutputTokens,
            CostUsdMicros = call.CostUsdMicros,
        });
        return Task.CompletedTask;
    }

    public async Task<AiModelPrice?> At(string model, DateTimeOffset at, CancellationToken cancellationToken) =>
        await db.AiModelPrices.AsNoTracking()
            .Where(p => p.Model == model && p.ValidFrom <= at)
            .OrderByDescending(p => p.ValidFrom)
            .Select(p => new AiModelPrice(p.InputUsdMicrosPerMtok, p.OutputUsdMicrosPerMtok))
            .FirstOrDefaultAsync(cancellationToken);
}