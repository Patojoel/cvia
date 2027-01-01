using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobSearches.Errors;

/// <summary>UC-121 R13 : plus aucune annonce à donner : rien n'est débité.</summary>
public sealed class JobSearchNothingLeft() : BusinessRuleViolation("JOB_SEARCH_NOTHING_NEW", "Vous avez déjà toutes ces offres.");