using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

/// <summary>Le plafond d'essais de tout le service sur 24 heures.</summary>
public sealed class JobSourceTrialLimit(int retryAfterSeconds)
    : TooManyRequestsError("JOB_SOURCE_TRIAL_LIMIT", "Le plafond d'essais du jour est atteint. Réessayez plus tard.", retryAfterSeconds);