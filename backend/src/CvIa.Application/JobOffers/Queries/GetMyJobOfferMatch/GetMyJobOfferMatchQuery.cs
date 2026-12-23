using CvIa.Application.Shared;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobOffers.Queries.GetMyJobOfferMatch;

/// <summary>UC-054 : le score de correspondance entre une offre du candidat et son CV global, gratuit.</summary>
public sealed record GetMyJobOfferMatchQuery(Guid UserId, Guid OfferId) : IQuery<JobOfferMatchResult>;