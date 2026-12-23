using CvIa.Application.Shared;

namespace CvIa.Application.JobOffers.Queries.GetMyJobOffer;

public sealed record GetMyJobOfferQuery(Guid UserId, Guid OfferId) : IQuery<JobOfferReadModel>;