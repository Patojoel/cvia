using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobSearches.Errors;

/// <summary>UC-121 R6 : le tri est fait ou en cours : il ne se redemande qu'après un échec.</summary>
public sealed class JobSearchRankingDone() : ConflictError("JOB_SEARCH_RANKING_DONE", "Ces offres sont déjà triées, ou le tri est en cours.");