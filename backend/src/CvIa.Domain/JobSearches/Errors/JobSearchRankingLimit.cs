using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobSearches.Errors;

/// <summary>UC-121 R6 : le tri a échoué trop de fois ; les offres restent.</summary>
public sealed class JobSearchRankingLimit()
    : TooManyRequestsError("JOB_SEARCH_RANKING_LIMIT", "Le tri n'a pas abouti. Vos offres restent disponibles.", 86_400);