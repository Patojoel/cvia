using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Queries.ListMyApplications;

public sealed record ListMyApplicationsQuery(Guid UserId) : IQuery<ApplicationsReadModel>;