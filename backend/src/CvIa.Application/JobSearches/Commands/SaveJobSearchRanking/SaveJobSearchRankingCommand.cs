using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.JobSearches.Commands.SaveJobSearchRanking;

/// <summary>Garde le tri des offres et termine la tâche. Envoyée par la tâche de fond, jamais par une route.</summary>
public sealed record SaveJobSearchRankingCommand(Guid UserId, Guid JobId, Guid SearchId, IReadOnlyList<(Guid ResultId, OfferFit Fit)> Fits)
    : ICommand<SaveJobSearchRankingResponse>, IRetriedOnConcurrencyConflict;