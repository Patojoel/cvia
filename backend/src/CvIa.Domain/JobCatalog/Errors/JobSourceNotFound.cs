using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSourceNotFound()
    : NotFoundError("JOB_SOURCE_NOT_FOUND", "Source introuvable.");