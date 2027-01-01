using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSourceTrialRunning()
    : ConflictError("JOB_SOURCE_TRIAL_RUNNING", "Un essai de cette source est déjà en cours.");