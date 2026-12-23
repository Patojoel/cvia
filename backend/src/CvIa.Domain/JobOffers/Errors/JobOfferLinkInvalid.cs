using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobOffers.Errors;

/// <summary>UC-052 : adresse refusée (autre protocole ou port, identifiants, réseau privé ou local).</summary>
public sealed class JobOfferLinkInvalid() : BusinessRuleViolation("JOB_OFFER_LINK_INVALID", "Ce lien n'est pas une page web publique. Envoyez une capture ou collez le texte.");