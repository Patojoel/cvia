using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobOffers.Errors;

/// <summary>UC-050 R2 : plus de 15 000 caractères.</summary>
public sealed class JobOfferTextTooLong() : BusinessRuleViolation("JOB_OFFER_TEXT_TOO_LONG", "Ce texte est trop long. Gardez seulement l'annonce.");