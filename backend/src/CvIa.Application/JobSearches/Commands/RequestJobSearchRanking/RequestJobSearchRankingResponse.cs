namespace CvIa.Application.JobSearches.Commands.RequestJobSearchRanking;

/// <summary>Le tri demandé.</summary>
/// <param name="JobId">La tâche à suivre ; la recherche dit où en est le tri (<c>ranking</c>).</param>
public sealed record RequestJobSearchRankingResponse(Guid JobId);