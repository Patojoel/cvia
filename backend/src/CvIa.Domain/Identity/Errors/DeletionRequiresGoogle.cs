using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>UC-010 R2 : un compte sans numéro confirme sa suppression par Google, pas par un code.</summary>
public sealed class DeletionRequiresGoogle() : BusinessRuleViolation("DELETION_REQUIRES_GOOGLE", "Confirmez la suppression avec votre compte Google.");