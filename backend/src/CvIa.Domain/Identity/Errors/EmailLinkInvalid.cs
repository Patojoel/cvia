using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Lien inconnu, déjà utilisé ou remplacé (UC-009 C2) : même réponse dans les trois cas.</summary>
public sealed class EmailLinkInvalid() : BusinessRuleViolation("EMAIL_LINK_INVALID", "Ce lien de confirmation n'est pas valable.");