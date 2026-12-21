using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Le compte a déjà un e-mail vérifié (UC-008 A3).</summary>
public sealed class EmailAlreadyVerified() : BusinessRuleViolation("EMAIL_ALREADY_VERIFIED", "Ce compte a déjà un e-mail vérifié.");