using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-062 : pas de lettre pour ce CV adapté, ou CV d'un autre compte (404).</summary>
public sealed class CoverLetterNotFound() : NotFoundError("COVER_LETTER_NOT_FOUND", "Ce CV adapté n'a pas encore de lettre de motivation.");