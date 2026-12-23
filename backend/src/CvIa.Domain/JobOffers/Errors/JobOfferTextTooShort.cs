using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobOffers.Errors;

/// <summary>UC-050 R2 : moins de 100 caractères.</summary>
public sealed class JobOfferTextTooShort() : BusinessRuleViolation("JOB_OFFER_TEXT_TOO_SHORT", "Ce texte est trop court pour une offre. Collez l'annonce entière.");