using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-047 R10 : une section vide ne s'améliore pas.</summary>
public sealed class CvSectionEmpty() : BusinessRuleViolation("CV_SECTION_EMPTY", "Remplissez d'abord cette section, puis demandez une amélioration.");