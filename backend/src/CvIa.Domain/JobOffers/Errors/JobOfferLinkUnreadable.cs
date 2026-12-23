using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobOffers.Errors;

/// <summary>UC-052 R4 : la page n'a pas pu être lue (protégée, trop lente, trop lourde, vide).</summary>
public sealed class JobOfferLinkUnreadable() : BusinessRuleViolation("JOB_OFFER_LINK_UNREADABLE", "Nous n'avons pas pu lire cette page. Envoyez une capture ou collez le texte.");