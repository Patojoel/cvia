using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobApplications.Errors;

/// <summary>UC-092 R3.</summary>
public sealed class FollowUpTooSoon() : BusinessRuleViolation("FOLLOW_UP_TOO_SOON", "Attendez 24 heures entre deux messages au même employeur.");