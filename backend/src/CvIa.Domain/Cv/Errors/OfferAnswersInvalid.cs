using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-068 : une réponse vise une demande, un niveau ou un poste inconnu.</summary>
public sealed class OfferAnswersInvalid()
    : BusinessRuleViolation("OFFER_ANSWERS_INVALID", "Ces réponses ne correspondent plus à l'offre ou à votre CV. Rechargez la page.");