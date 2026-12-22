using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>Le compte n'a pas de photo (ou pas de retouche demandée).</summary>
public sealed class CvPhotoNotFound() : NotFoundError("CV_PHOTO_NOT_FOUND", "Vous n'avez pas encore de photo.");