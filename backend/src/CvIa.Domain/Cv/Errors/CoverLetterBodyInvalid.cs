using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-062 R6 : une lettre vide ou trop longue.</summary>
public sealed class CoverLetterBodyInvalid() : BusinessRuleViolation("COVER_LETTER_BODY_INVALID", "La lettre doit faire de 1 à 5 000 caractères.");