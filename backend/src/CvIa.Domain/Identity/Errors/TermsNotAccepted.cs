using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

public sealed class TermsNotAccepted()
    : BusinessRuleViolation("TERMS_NOT_ACCEPTED", "Les conditions d'utilisation doivent être acceptées.");