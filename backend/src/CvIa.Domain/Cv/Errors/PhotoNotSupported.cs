using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-040 R1 : ni JPEG, ni PNG, ni WebP, ou plus de 2 Mo.</summary>
public sealed class PhotoNotSupported() : BusinessRuleViolation("PHOTO_NOT_SUPPORTED", "Cette photo n'est pas acceptée. Choisissez une image JPEG, PNG ou WebP de 2 Mo au plus.");