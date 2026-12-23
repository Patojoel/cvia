using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-061 : seul un CV adapté prêt se duplique ou se télécharge.</summary>
public sealed class TailoredCvNotReady() : BusinessRuleViolation("TAILORED_CV_NOT_READY", "Ce CV adapté est encore en préparation. Attendez la fin de la génération.");