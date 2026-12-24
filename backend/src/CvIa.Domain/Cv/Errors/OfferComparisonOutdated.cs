using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-068 R4, R10 : l'offre, le CV ou la phrase affichée a changé depuis la lecture des questions.</summary>
public sealed class OfferComparisonOutdated()
    : ConflictError("OFFER_COMPARISON_OUTDATED", "L'offre ou votre CV a changé. Relisez les questions avant de répondre.");