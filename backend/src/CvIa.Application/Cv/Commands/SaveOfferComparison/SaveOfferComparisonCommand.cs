using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveOfferComparison;

/// <summary>Le résultat de la tâche <c>offer.compare</c>, déjà filtré.</summary>
public sealed record SaveOfferComparisonCommand(Guid UserId, Guid OfferId, Guid JobId, IReadOnlyList<OfferDemand> Demands)
    : ICommand<SaveOfferComparisonResponse>;