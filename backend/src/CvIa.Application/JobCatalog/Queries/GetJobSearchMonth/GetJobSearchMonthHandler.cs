using System.Globalization;

using CvIa.Application.JobCatalog.Queries.GetJobCatalogOverview;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobCatalog.Queries.GetJobSearchMonth;

public sealed class GetJobSearchMonthHandler(
    IGetJobSearchMonthReader reader,
    IProviderBudgetRepository budgets,
    IProviderUsage usage,
    NightSchedule schedule,
    TimeProvider clock)
    : IQueryHandler<GetJobSearchMonthQuery, JobSearchMonthReadModel>
{
    private static readonly string[] Usages = ["reading", "trial", "classify", "search_ranking", "alert_ranking"];

    public async Task<JobSearchMonthReadModel> Handle(GetJobSearchMonthQuery query, CancellationToken cancellationToken)
    {
        var from = schedule.StartOfDay(query.Month);
        var to = schedule.StartOfDay(query.Month.AddMonths(1));
        var searches = await reader.Searches(from, to, cancellationToken);
        var ai = await reader.Ai(from, to, cancellationToken);
        var credits = await reader.Credits(from, to, cancellationToken);
        var without = await reader.WithoutResult(query.Month, from, to, schedule.Zone.Id, cancellationToken);
        var now = clock.GetUtcNow();
        return new JobSearchMonthReadModel(
            query.Month.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            searches,
            [.. ai.OrderBy(line => Array.IndexOf(Usages, line.Usage))],
            // Le fournisseur ne dit que la période en cours : rien pour un mois passé.
            now >= from && now < to ? await Apify(now, cancellationToken) : null,
            credits,
            Domain.JobSearches.WithoutResult.Summarize(without));
    }

    // R3 : la dernière valeur connue, avec sa date, tant que sa période n'est pas finie.
    private async Task<ApifyBudgetReadModel?> Apify(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (usage.Allowance is not { } allowance
            || await budgets.Find(ProviderBudget.Apify, cancellationToken) is not { } budget
            || budget.RenewsAt <= now)
        {
            return null;
        }

        var launched = await budgets.CountSearchesSince(
            budget.CountsSearchesFrom, now - ProviderBudget.PendingSearchCountsFor, cancellationToken);
        return ApifyBudgetReadModel.Of(budget, allowance, launched);
    }
}