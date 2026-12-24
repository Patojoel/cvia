using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobApplications.Errors;

/// <summary>UC-090 R5 : un seul destinataire, bien formé.</summary>
public sealed class ApplicationRecipientInvalid() : BusinessRuleViolation("APPLICATION_RECIPIENT_INVALID", "Vérifiez l'adresse ou le numéro de l'employeur.");