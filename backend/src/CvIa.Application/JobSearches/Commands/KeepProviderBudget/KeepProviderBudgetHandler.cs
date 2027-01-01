using CvIa.Application.Shared;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Commands.KeepProviderBudget;

public sealed class KeepProviderBudgetHandler(IProviderBudgetRepository budgets)
    : ICommandHandler<KeepProviderBudgetCommand, KeepProviderBudgetResponse>
{
    public async Task<KeepProviderBudgetResponse> Handle(KeepProviderBudgetCommand command, CancellationToken cancellationToken)
    {
        var usage = command.Usage;
        var read = ProviderBudget.Read(usage.LimitUsd, usage.UsedUsd, usage.RenewsAt, command.ReadAt);
        if (await budgets.Lock(read.Provider, cancellationToken) is { } kept && kept.ReadAt > read.ReadAt)
        {
            return new KeepProviderBudgetResponse(IsKept: false);
        }

        await budgets.Save(read, cancellationToken);
        return new KeepProviderBudgetResponse(IsKept: true);
    }
}