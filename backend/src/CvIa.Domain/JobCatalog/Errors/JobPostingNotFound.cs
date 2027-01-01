using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobPostingNotFound()
    : NotFoundError("JOB_POSTING_NOT_FOUND", "Annonce introuvable.");