using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobSearches.Errors;

/// <summary>UC-096 R13 : 30 recherches de 10 offres sur les 30 derniers jours, le budget est commun à tous les comptes.</summary>
public sealed class JobSearchMonthlyLimit() : BusinessRuleViolation("JOB_SEARCH_MONTHLY_LIMIT", "Vous avez demandé 300 offres en 30 jours. Rouvrez vos recherches récentes, ou revenez dans quelques jours.");