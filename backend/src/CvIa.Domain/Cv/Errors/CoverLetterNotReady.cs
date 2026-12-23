using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-062 R6 : une lettre se retouche une fois écrite.</summary>
public sealed class CoverLetterNotReady() : BusinessRuleViolation("COVER_LETTER_NOT_READY", "La lettre est encore en cours d'écriture. Attendez la fin.");