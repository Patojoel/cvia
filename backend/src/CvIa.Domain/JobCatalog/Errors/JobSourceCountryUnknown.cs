using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSourceCountryUnknown()
    : BusinessRuleViolation("JOB_SOURCE_COUNTRY_UNKNOWN", "Ce code de pays n'est pas connu.");