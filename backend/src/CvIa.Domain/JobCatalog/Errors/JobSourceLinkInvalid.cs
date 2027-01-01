using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSourceLinkInvalid()
    : BusinessRuleViolation("JOB_SOURCE_LINK_INVALID", "Cette adresse de liste n'est pas une page publique lisible.");