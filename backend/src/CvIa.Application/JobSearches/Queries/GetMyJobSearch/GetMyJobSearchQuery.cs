using CvIa.Application.Shared;

namespace CvIa.Application.JobSearches.Queries.GetMyJobSearch;

/// <summary>UC-096 : une recherche du candidat et ses offres, rangées.</summary>
public sealed record GetMyJobSearchQuery(Guid UserId, Guid SearchId) : IQuery<JobSearchReadModel>;