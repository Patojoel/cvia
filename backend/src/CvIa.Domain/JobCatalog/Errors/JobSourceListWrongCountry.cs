using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSourceListWrongCountry()
    : BusinessRuleViolation("JOB_SOURCE_LIST_WRONG_COUNTRY", "Cette liste est celle d'un autre pays.");