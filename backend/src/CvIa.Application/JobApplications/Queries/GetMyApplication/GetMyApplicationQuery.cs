using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Queries.GetMyApplication;

public sealed record GetMyApplicationQuery(Guid UserId, Guid ApplicationId) : IQuery<ApplicationReadModel>;