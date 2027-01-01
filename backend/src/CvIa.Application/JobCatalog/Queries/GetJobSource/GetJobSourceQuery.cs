using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Queries.GetJobSource;

/// <summary>UC-119 : une source et tout son contrôle.</summary>
public sealed record GetJobSourceQuery(Guid SourceId) : IQuery<JobSourceDetailReadModel>;