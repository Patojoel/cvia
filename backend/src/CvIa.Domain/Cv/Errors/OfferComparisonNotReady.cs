using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-068 : l'offre n'est pas encore comparée au CV.</summary>
public sealed class OfferComparisonNotReady()
    : BusinessRuleViolation("OFFER_COMPARISON_NOT_READY", "L'offre n'est pas encore comparée à votre CV. Réessayez dans un instant.");