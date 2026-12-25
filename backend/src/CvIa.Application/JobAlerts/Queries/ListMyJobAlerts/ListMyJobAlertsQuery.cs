using CvIa.Application.Shared;

namespace CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;

public sealed record ListMyJobAlertsQuery(Guid UserId) : IQuery<JobAlertsReadModel>;