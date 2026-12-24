using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.GetMyOfferComparison;

public sealed record GetMyOfferComparisonQuery(Guid UserId, Guid OfferId) : IQuery<OfferComparisonReadModel>;