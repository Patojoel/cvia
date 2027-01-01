using CvIa.Application.Shared;

namespace CvIa.Application.JobSearches.Commands.RequestJobSearchRanking;

/// <summary>UC-121 R6 : redemander le tri d'une recherche dont le dernier tri a échoué. Gratuit.</summary>
public sealed record RequestJobSearchRankingCommand(Guid UserId, Guid SearchId, string IdempotencyKey)
    : ICommand<RequestJobSearchRankingResponse>;