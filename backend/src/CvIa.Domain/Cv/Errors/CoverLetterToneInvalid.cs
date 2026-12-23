using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-062 R3 : un ton inconnu.</summary>
public sealed class CoverLetterToneInvalid() : BusinessRuleViolation("COVER_LETTER_TONE_INVALID", "Choisissez un ton : formel, administratif ou moderne.");