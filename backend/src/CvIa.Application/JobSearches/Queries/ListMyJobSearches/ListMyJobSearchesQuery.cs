using CvIa.Application.Shared;

namespace CvIa.Application.JobSearches.Queries.ListMyJobSearches;

/// <summary>UC-096 R11 : les recherches du candidat, la plus récente d'abord (20 au plus).</summary>
public sealed record ListMyJobSearchesQuery(Guid UserId) : IQuery<IReadOnlyList<JobSearchSummary>>;