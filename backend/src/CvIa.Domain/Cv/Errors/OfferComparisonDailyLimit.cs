using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-068 : trop de comparaisons gratuites en 24 heures (chacune est un appel IA).</summary>
public sealed class OfferComparisonDailyLimit()
    : BusinessRuleViolation("OFFER_COMPARISON_DAILY_LIMIT", "Vous avez comparé beaucoup d'offres aujourd'hui. Revenez demain, ou adaptez votre CV sans les questions.");