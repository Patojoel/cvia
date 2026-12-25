using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-097 R4 : rien à traduire, et rien à payer.</summary>
public sealed class CvAlreadyInLanguage() : BusinessRuleViolation("CV_ALREADY_IN_LANGUAGE", "Ce CV est déjà écrit dans cette langue. Choisissez l'autre langue.");