using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobApplications.Errors;

/// <summary>UC-092 R3.</summary>
public sealed class FollowUpLimit() : BusinessRuleViolation("FOLLOW_UP_LIMIT", "Vous avez déjà relancé 3 fois cet employeur.");