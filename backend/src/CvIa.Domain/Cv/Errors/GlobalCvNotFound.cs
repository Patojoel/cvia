using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-035 : le compte n'a pas encore de CV global.</summary>
public sealed class GlobalCvNotFound() : NotFoundError("GLOBAL_CV_NOT_FOUND", "Vous n'avez pas encore de CV global.");