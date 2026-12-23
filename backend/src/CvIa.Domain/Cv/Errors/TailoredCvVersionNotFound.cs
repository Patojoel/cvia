using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-065 : version absente (plus gardée, ou d'un autre compte).</summary>
public sealed class TailoredCvVersionNotFound() : NotFoundError("VERSION_NOT_FOUND", "Cette version n'est plus disponible.");