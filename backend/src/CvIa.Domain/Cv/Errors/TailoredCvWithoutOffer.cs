using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-097 R5 : la traduction du CV global ne vise aucune offre ; ni lettre, ni score sur une offre.</summary>
public sealed class TailoredCvWithoutOffer() : BusinessRuleViolation("TAILORED_CV_WITHOUT_OFFER", "Ce CV n'est lié à aucune offre. Adaptez d'abord votre CV à une offre.");