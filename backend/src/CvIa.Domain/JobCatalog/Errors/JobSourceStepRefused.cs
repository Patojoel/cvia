using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSourceStepRefused()
    : ConflictError("JOB_SOURCE_STEP_REFUSED", "L'étape de la source ne permet pas ce geste.");