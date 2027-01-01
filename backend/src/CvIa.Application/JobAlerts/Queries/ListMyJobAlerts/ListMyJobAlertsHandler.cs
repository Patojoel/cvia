using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;

/// <summary>« Et n autres » se calcule ici, à chaque lecture : rien n'en est gardé.</summary>
public sealed class ListMyJobAlertsHandler(
    IMyJobAlertsReader reader, AlertNight night, IOpenPostings postings, IQueryDispatcher queries, TimeProvider clock)
    : IQueryHandler<ListMyJobAlertsQuery, JobAlertsReadModel>
{
    public async Task<JobAlertsReadModel> Handle(ListMyJobAlertsQuery query, CancellationToken cancellationToken)
    {
        var alerts = await reader.Alerts(query.UserId, cancellationToken);
        var offers = await reader.Offers(query.UserId, clock.GetUtcNow() - JobAlertRules.KeepFor, cancellationToken);
        if (alerts.Count > 0)
        {
            var me = await queries.Send(new GetMeQuery(query.UserId), cancellationToken);
            var isWaiting = !(await postings.ReadyCountries(cancellationToken)).Contains(me.CountryCode);
            var others = await night.Others(
                query.UserId,
                alerts.Select(a => (a.Id, new JobAlertCriteria(a.Job, a.Town, a.ContractType, a.MinLevel))),
                me.CountryCode,
                cancellationToken);
            alerts = [.. alerts.Select(alert =>
            {
                var count = others.Count(p => p.Alerts[0].Id == alert.Id);
                return alert with { IsWaiting = isWaiting, Others = new AlertOthers(count, JobSearchRules.PriceOf(count)) };
            })];
        }

        return new JobAlertsReadModel(alerts, offers, JobAlertRules.MaxAlerts, JobAlertRules.MaxOffersPerDay);
    }
}