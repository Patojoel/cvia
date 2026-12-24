using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobApplications.Errors;

/// <summary>UC-090 R2 : une candidature par offre.</summary>
public sealed class ApplicationAlreadyExists() : ConflictError("APPLICATION_ALREADY_EXISTS", "Vous avez déjà postulé à cette offre.");