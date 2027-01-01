using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSourceListCountryUnsaid()
    : BusinessRuleViolation("JOB_SOURCE_LIST_COUNTRY_UNSAID", "La liste ne dit pas son pays : confirmez-le.");