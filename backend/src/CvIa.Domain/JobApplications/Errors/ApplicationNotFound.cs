using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobApplications.Errors;

/// <summary>Candidature absente ou d'un autre compte (404, jamais 403).</summary>
public sealed class ApplicationNotFound() : NotFoundError("APPLICATION_NOT_FOUND", "Cette candidature est introuvable.");