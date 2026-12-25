using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.Shared;

namespace CvIa.Application.JobSearches.Commands.OpenFoundOffer;

/// <summary>UC-096 R8 : faire d'une offre trouvée une offre du candidat, gratuitement. Elle garde l'id du résultat.</summary>
public sealed record OpenFoundOfferCommand(Guid UserId, Guid SearchId, Guid ResultId) : ICommand<SubmitJobOfferResponse>;