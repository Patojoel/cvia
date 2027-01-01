using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSourceListInvalid()
    : BusinessRuleViolation("JOB_SOURCE_LIST_INVALID", "Ce fichier n'est pas une liste de sources lisible, ou il dépasse 1 000 lignes.");