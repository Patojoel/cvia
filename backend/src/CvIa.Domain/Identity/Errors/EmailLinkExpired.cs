using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Le lien a plus de 24 h (UC-009 C2).</summary>
public sealed class EmailLinkExpired() : BusinessRuleViolation("EMAIL_LINK_EXPIRED", "Ce lien de confirmation a expiré.");