using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSourceReadingRefused()
    : BusinessRuleViolation("JOB_SOURCE_READING_REFUSED", "La lecture de cette source est refusée.");