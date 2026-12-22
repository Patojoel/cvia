using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>UC-010 R5 : un compte en cours de suppression ne se connecte plus.</summary>
public sealed class AccountDeletionPending() : BusinessRuleViolation("ACCOUNT_DELETION_PENDING", "Ce compte est en cours de suppression.");