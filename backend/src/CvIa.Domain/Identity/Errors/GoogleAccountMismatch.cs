using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>UC-010 R2 : la confirmation Google doit venir du compte Google lié à ce compte.</summary>
public sealed class GoogleAccountMismatch() : BusinessRuleViolation("GOOGLE_ACCOUNT_MISMATCH", "Ce compte Google n'est pas celui de votre compte.");