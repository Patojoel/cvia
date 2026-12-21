using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Google ne garantit pas l'e-mail du compte : on ne crée pas le compte (UC-004 R7).</summary>
public sealed class GoogleEmailNotVerified()
    : BusinessRuleViolation("GOOGLE_EMAIL_NOT_VERIFIED", "Google n'a pas vérifié l'adresse e-mail de ce compte.");