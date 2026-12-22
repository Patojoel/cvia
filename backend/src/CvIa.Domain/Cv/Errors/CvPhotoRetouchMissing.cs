using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-046 R7 : utiliser une retouche qui n'existe pas (jamais faite, ou effacée par une nouvelle photo).</summary>
public sealed class CvPhotoRetouchMissing() : ConflictError("PHOTO_RETOUCH_MISSING", "Cette photo n'a pas de retouche.");