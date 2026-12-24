using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobApplications.Errors;

/// <summary>UC-091 R2 : étape inconnue, ou entretien sans date plausible.</summary>
public sealed class ApplicationStepInvalid() : BusinessRuleViolation("APPLICATION_STEP_INVALID", "Indiquez la date de l'entretien.");