using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>UC-070 R2 : le rôle admin demande un numéro vérifié.</summary>
public sealed class AdminRequiresVerifiedPhone()
    : BusinessRuleViolation("ADMIN_REQUIRES_VERIFIED_PHONE", "Le rôle admin demande un compte au numéro vérifié.");