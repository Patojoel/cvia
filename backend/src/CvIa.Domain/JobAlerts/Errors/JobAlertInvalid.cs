using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobAlerts.Errors;

/// <summary>UC-103 R1 : un type de contrat ou une proximité hors de la liste.</summary>
public sealed class JobAlertInvalid() : BusinessRuleViolation("JOB_ALERT_INVALID", "Choisissez un contrat et une proximité de la liste.");