using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.Shared;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobOffers.Commands.SubmitFoundJobOffer;

/// <summary>
/// UC-096 R8 : lire une offre trouvée par une recherche, à partir de son texte. <paramref name="PageUrl"/> : l'adresse où postuler, gardée
/// dans la fiche mais jamais ouverte. <paramref name="Sheet"/> : la fiche déjà lue d'une annonce de notre base (UC-121 R7) ; sans elle, le texte
/// est lu. Envoyée par le module <c>JobSearches</c>, jamais par une route.
/// </summary>
public sealed record SubmitFoundJobOfferCommand(Guid UserId, Guid OfferId, string Text, string PageUrl, JobOfferSheet? Sheet = null)
    : ICommand<SubmitJobOfferResponse>;