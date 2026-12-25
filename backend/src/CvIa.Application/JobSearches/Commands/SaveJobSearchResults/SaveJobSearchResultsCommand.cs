using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Commands.SaveJobSearchResults;

/// <summary>Garde les offres trouvées, déjà rangées, et termine la tâche. Envoyée par la tâche de fond, jamais par une route.</summary>
public sealed record SaveJobSearchResultsCommand(Guid UserId, Guid SearchId, IReadOnlyList<(JobPosting Posting, OfferFit? Fit)> Offers)
    : ICommand<SaveJobSearchResultsResponse>, IRetriedOnConcurrencyConflict;