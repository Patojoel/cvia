using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>L'e-mail du compte Google appartient déjà à un autre compte (UC-004 R4).</summary>
public sealed class EmailAlreadyUsed() : BusinessRuleViolation("EMAIL_ALREADY_USED", "Cette adresse e-mail est déjà utilisée par un autre compte.");