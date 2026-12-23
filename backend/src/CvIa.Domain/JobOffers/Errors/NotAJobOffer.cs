using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobOffers.Errors;

/// <summary>UC-050 R8 : le texte lu n'est pas une offre d'emploi.</summary>
public sealed class NotAJobOffer() : BusinessRuleViolation("NOT_A_JOB_OFFER", "Ce texte ne ressemble pas à une offre d'emploi.");