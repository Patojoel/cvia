using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.ListMyTailoredCvUpdates;

/// <summary>Un CV adapté prêt, son document et le CV global d'origine (UC-069).</summary>
public sealed record TailoredCvDocumentRow(
    Guid Id, Guid? OfferId, string Title, int? ScoreAfter, DateTimeOffset CreatedAt, string Language, CvDocument Document, CvDocument? Original);

public interface IMyTailoredCvDocumentsReader
{
    /// <summary>Les CV adaptés prêts, les plus récents en premier (100 au plus).</summary>
    Task<IReadOnlyList<TailoredCvDocumentRow>> List(Guid userId, CancellationToken cancellationToken);
}