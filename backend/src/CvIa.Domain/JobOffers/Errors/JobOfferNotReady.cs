using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobOffers.Errors;

/// <summary>UC-053 : l'offre n'est pas encore lue.</summary>
public sealed class JobOfferNotReady() : BusinessRuleViolation("JOB_OFFER_NOT_READY", "Cette offre est encore en lecture.");