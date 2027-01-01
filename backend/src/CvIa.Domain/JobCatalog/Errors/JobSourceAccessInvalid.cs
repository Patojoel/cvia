using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSourceAccessInvalid()
    : BusinessRuleViolation("JOB_SOURCE_ACCESS_INVALID", "Ce réglage de lecture est inconnu ou trop long.");