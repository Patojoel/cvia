using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobSearches.Errors;

/// <summary>UC-096 R13 : 10 recherches sur les dernières 24 heures.</summary>
public sealed class JobSearchDailyLimit() : BusinessRuleViolation("JOB_SEARCH_DAILY_LIMIT", "Vous avez fait beaucoup de recherches aujourd'hui. Revenez demain.");