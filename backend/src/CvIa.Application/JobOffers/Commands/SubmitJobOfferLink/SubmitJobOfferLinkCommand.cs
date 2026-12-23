using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.Shared;

namespace CvIa.Application.JobOffers.Commands.SubmitJobOfferLink;

/// <summary>UC-052 : donner une offre par son lien, lue gratuitement ; un lien déjà lu est réutilisé tout de suite (R5).</summary>
public sealed record SubmitJobOfferLinkCommand(Guid UserId, Guid OfferId, string Url) : ICommand<SubmitJobOfferResponse>;