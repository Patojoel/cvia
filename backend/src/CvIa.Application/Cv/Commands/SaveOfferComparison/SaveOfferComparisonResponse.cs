namespace CvIa.Application.Cv.Commands.SaveOfferComparison;

/// <summary><paramref name="IsSaved"/> : faux si une comparaison plus récente l'a remplacée.</summary>
public sealed record SaveOfferComparisonResponse(Guid OfferId, bool IsSaved);