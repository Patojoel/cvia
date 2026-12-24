namespace CvIa.Application.Cv.Commands.RequestOfferComparison;

/// <summary>La comparaison lancée, ou celle qui vaut déjà : à lire par <c>GET /me/job-offers/{id}/comparison</c>.</summary>
public sealed record RequestOfferComparisonResponse(Guid OfferId, Guid JobId);