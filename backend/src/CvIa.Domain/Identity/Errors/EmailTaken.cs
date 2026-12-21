using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>L'adresse est déjà vérifiée sur un autre compte (UC-008 A4, UC-009 C3).</summary>
public sealed class EmailTaken() : BusinessRuleViolation("EMAIL_TAKEN", "Cette adresse e-mail est déjà utilisée par un autre compte.");