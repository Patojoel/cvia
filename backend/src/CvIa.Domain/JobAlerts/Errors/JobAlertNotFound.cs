using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobAlerts.Errors;

/// <summary>Alerte ou offre d'alerte absente, effacée ou d'un autre compte (404, jamais 403).</summary>
public sealed class JobAlertNotFound() : NotFoundError("JOB_ALERT_NOT_FOUND", "Cette alerte ou cette offre n'existe pas ou plus.");