using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobApplications.Errors;

/// <summary>UC-091 R4.</summary>
public sealed class ApplicationNoteTooLong() : BusinessRuleViolation("APPLICATION_NOTE_TOO_LONG", "Votre note est trop longue : 2 000 caractères au plus.");