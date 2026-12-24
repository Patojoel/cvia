using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobApplications.Errors;

/// <summary>UC-092 R3 : aucune relance après une réponse.</summary>
public sealed class ApplicationClosed() : BusinessRuleViolation("APPLICATION_CLOSED", "Cette candidature a déjà une réponse.");