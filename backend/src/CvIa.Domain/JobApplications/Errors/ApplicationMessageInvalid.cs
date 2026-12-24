using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobApplications.Errors;

/// <summary>UC-090 : message ou objet vide, ou trop long.</summary>
public sealed class ApplicationMessageInvalid() : BusinessRuleViolation("APPLICATION_MESSAGE_INVALID", "Écrivez un message de 4 000 caractères au plus, avec un objet pour un e-mail.");