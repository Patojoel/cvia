using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.RequestOfferComparison;

/// <summary>UC-068 : comparer une offre prête au CV global, gratuitement. <paramref name="Language"/> (fr ou en) : la langue des questions.</summary>
public sealed record RequestOfferComparisonCommand(Guid UserId, Guid OfferId, string Language) : ICommand<RequestOfferComparisonResponse>;