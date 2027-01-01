using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobCatalog.Queries.GetJobCatalogOverview;

public sealed class GetJobCatalogOverviewHandler(
    IGetJobCatalogOverviewReader reader,
    ISourceFiguresReader figures,
    IProviderBudgetRepository budgets,
    IProviderUsage usage,
    JobCatalogLimits limits,
    NightSchedule schedule,
    TimeProvider clock)
    : IQueryHandler<GetJobCatalogOverviewQuery, JobCatalogOverviewReadModel>
{
    private const int MostFailures = 20;

    public async Task<JobCatalogOverviewReadModel> Handle(GetJobCatalogOverviewQuery query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var countries = await reader.Countries(today, cancellationToken);
        var apify = await ApifyBudget(cancellationToken);
        var lastNight = await LastNight(today, cancellationToken);
        return new(countries, apify, await Todo(countries, apify, lastNight, today, cancellationToken), lastNight);
    }

    private async Task<IReadOnlyList<JobCatalogTodoReadModel>> Todo(
        IReadOnlyList<PreparedCountryReadModel> countries, ApifyBudgetReadModel? apify, LastNightReadModel? lastNight,
        DateOnly today, CancellationToken cancellationToken)
    {
        // « Cette nuit » : celle d'aujourd'hui une fois finie, celle d'hier avant.
        var night = schedule.NightOf(clock.GetUtcNow().AddHours(-schedule.EndHour));
        var since = schedule.StartOfDay(night);
        var sources = await reader.SourcesToHandle(night, since, cancellationToken);
        var read = await figures.Read([.. sources.Select(source => source.SourceId!.Value)], today, cancellationToken);
        return JobCatalogTodo.Of(
            [
                .. sources.Select(source => source with
                {
                    Reason = source.Reason ?? (source.Kind == JobCatalogTodo.SourceBroken ? read[source.SourceId!.Value].FailureReason : null),
                    LastReadOn = read[source.SourceId!.Value].LastReadOn,
                }),
            ],
            countries,
            limits,
            isAiCapReached: lastNight is { MaxAiReadings: > 0 } && lastNight.Night >= night && lastNight.AiReadings >= lastNight.MaxAiReadings,
            apify,
            await reader.IsNightWithoutReading(night, since, cancellationToken));
    }

    private async Task<LastNightReadModel?> LastNight(DateOnly today, CancellationToken cancellationToken)
    {
        if (await reader.LastNight(limits.TimeZone, cancellationToken) is not { } night)
        {
            return null;
        }

        var sources = await figures.Read([.. night.Failures.Select(failure => failure.SourceId)], today, cancellationToken);
        return night with
        {
            MaxAiReadings = limits.MaxAiReadingsPerNight,
            Failures =
            [
                .. night.Failures
                    .Select(failure => failure with
                    {
                        FailedNights = sources[failure.SourceId].FailedNights,
                        LastReadOn = sources[failure.SourceId].LastReadOn,
                    })
                    .OrderByDescending(failure => failure.FailedNights)
                    .ThenBy(failure => failure.Name, StringComparer.Ordinal)
                    .ThenBy(failure => failure.SourceId)
                    .Take(MostFailures),
            ],
        };
    }

    private async Task<ApifyBudgetReadModel?> ApifyBudget(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (usage.Allowance is not { } allowance
            || await budgets.Find(ProviderBudget.Apify, cancellationToken) is not { } budget
            || !budget.IsKnownAt(now))
        {
            return null;
        }

        var launched = await budgets.CountSearchesSince(
            budget.CountsSearchesFrom, now - ProviderBudget.PendingSearchCountsFor, cancellationToken);
        return ApifyBudgetReadModel.Of(budget, allowance, launched);
    }
}