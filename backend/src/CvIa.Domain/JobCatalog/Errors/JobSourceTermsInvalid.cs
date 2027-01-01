using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSourceTermsInvalid()
    : BusinessRuleViolation("JOB_SOURCE_TERMS_INVALID", "Notez ce que disent les conditions, qui les a lues et quand, à une date passée.");