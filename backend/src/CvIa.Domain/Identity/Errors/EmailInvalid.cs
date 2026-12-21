using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>L'adresse e-mail est mal formée (UC-008 A2).</summary>
public sealed class EmailInvalid() : BusinessRuleViolation("EMAIL_INVALID", "Cette adresse e-mail n'est pas valide.");