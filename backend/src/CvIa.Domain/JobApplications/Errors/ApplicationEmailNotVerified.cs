using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobApplications.Errors;

/// <summary>UC-090 R6 : sans adresse vérifiée, la réponse n'arriverait nulle part.</summary>
public sealed class ApplicationEmailNotVerified() : BusinessRuleViolation("APPLICATION_EMAIL_NOT_VERIFIED", "Ajoutez et confirmez votre e-mail dans votre profil : l'employeur vous répondra à cette adresse.");