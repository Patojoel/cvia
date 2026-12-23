using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobOffers.Errors;

/// <summary>UC-050 R6 : 20 offres sur les dernières 24 heures.</summary>
public sealed class JobOfferDailyLimit() : BusinessRuleViolation("JOB_OFFER_DAILY_LIMIT", "Vous avez lu beaucoup d'offres aujourd'hui. Revenez demain.");