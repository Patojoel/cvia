using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Commands.HideOffer;

/// <summary>UC-113 R6 : retirer une offre de « Mes offres ».</summary>
public sealed record HideOfferCommand(Guid UserId, Guid OfferId) : ICommand<HideOfferResponse>;