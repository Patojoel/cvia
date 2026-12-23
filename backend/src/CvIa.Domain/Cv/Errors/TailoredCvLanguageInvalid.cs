using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-060 R4 : français ou anglais.</summary>
public sealed class TailoredCvLanguageInvalid() : BusinessRuleViolation("TAILORED_CV_LANGUAGE_INVALID", "Choisissez le français ou l'anglais.");