using CvIa.Application.Shared;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Commands.SaveJobSearchResults;

/// <summary>
/// Garde les annonces trouvées chez le fournisseur et termine la tâche. Envoyée par la tâche de fond, jamais par une route.
/// </summary>
public sealed record SaveJobSearchResultsCommand(Guid UserId, Guid JobId, Guid SearchId, IReadOnlyList<JobPosting> Postings)
    : ICommand<SaveJobSearchResultsResponse>, IRetriedOnConcurrencyConflict;