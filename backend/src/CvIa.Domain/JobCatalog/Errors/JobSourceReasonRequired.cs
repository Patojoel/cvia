using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSourceReasonRequired()
    : BusinessRuleViolation("JOB_SOURCE_REASON_REQUIRED", "Ce geste demande une raison écrite.");