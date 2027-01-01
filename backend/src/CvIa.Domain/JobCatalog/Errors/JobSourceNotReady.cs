using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSourceNotReady()
    : BusinessRuleViolation("JOB_SOURCE_NOT_READY", "Il manque une réponse du contrôle ou un essai réussi.");