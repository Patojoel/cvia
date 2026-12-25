using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobAlerts.Errors;

/// <summary>UC-103 R2 : 3 alertes au plus par compte.</summary>
public sealed class JobAlertLimit() : BusinessRuleViolation("JOB_ALERT_LIMIT", "Vous avez déjà 3 alertes. Supprimez-en une pour en ajouter une autre.");