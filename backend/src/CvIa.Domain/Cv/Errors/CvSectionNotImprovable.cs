using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-047 R2 : section inconnue, ou exclue de l'amélioration (expériences, formations, identité, langues, référents).</summary>
public sealed class CvSectionNotImprovable() : BusinessRuleViolation("CV_SECTION_NOT_IMPROVABLE", "Cette section ne peut pas être améliorée par l'IA.");