using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Documents.Errors;

/// <summary>UC-045 : un format qui n'existe pas.</summary>
public sealed class CvFormatUnknown() : BusinessRuleViolation("CV_FORMAT_UNKNOWN", "Ce format de CV n'existe pas.");