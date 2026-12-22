using CvIa.Domain.Documents;

namespace CvIa.Application.Documents.Queries.GetMyCvStyle;

/// <summary>L'apparence mémorisée d'un compte, ou <c>null</c>.</summary>
public interface ICvStyleReader
{
    Task<CvStyleSettings?> Find(Guid userId, CancellationToken cancellationToken);
}