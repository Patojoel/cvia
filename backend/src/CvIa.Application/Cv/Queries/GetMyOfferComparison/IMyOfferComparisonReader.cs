using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyOfferComparison;

/// <summary>Une ligne de lecture : la comparaison, ses réponses et la fin de sa tâche.</summary>
public sealed record OfferComparisonRow(
    string SourceHash, IReadOnlyList<OfferDemand>? Demands, IReadOnlyList<OfferAnswerReadModel> Answers, string? Outcome);

public interface IMyOfferComparisonReader
{
    Task<OfferComparisonRow?> Find(Guid userId, Guid offerId, CancellationToken cancellationToken);
}