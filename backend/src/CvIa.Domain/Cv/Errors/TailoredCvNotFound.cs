using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-061 : CV adapté absent, ou d'un autre compte (404, jamais 403).</summary>
public sealed class TailoredCvNotFound() : NotFoundError("TAILORED_CV_NOT_FOUND", "Ce CV adapté n'existe pas.");