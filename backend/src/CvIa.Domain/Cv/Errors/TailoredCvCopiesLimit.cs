using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-061 : une copie est gratuite, donc bornée ; un CV adapté payé n'est jamais refusé pour cette raison.</summary>
public sealed class TailoredCvCopiesLimit()
    : BusinessRuleViolation("TAILORED_CV_COPIES_LIMIT", "Vous avez beaucoup de CV adaptés. Supprimez ceux qui ne servent plus, puis recommencez.");