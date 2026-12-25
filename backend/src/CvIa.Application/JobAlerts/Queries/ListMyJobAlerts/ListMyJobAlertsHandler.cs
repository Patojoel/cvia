using CvIa.Application.Shared;
using CvIa.Domain.JobAlerts;

namespace CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;

public sealed class ListMyJobAlertsHandler(IMyJobAlertsReader reader, TimeProvider clock) : IQueryHandler<ListMyJobAlertsQuery, JobAlertsReadModel>
{
    public async Task<JobAlertsReadModel> Handle(ListMyJobAlertsQuery query, CancellationToken cancellationToken) => new(
        await reader.Alerts(query.UserId, cancellationToken),
        await reader.Offers(query.UserId, clock.GetUtcNow() - JobAlertRules.KeepFor, cancellationToken),
        JobAlertRules.MaxAlerts);
}