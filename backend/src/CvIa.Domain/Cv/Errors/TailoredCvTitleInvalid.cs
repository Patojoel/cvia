using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-061 R2 : le titre fait 1 à 60 caractères.</summary>
public sealed class TailoredCvTitleInvalid() : BusinessRuleViolation("TAILORED_CV_TITLE_INVALID", "Le titre doit faire de 1 à 60 caractères.");