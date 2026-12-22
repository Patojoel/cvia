using CvIa.Domain.Cv;

namespace CvIa.Application.Documents.Queries.GetMyCvDocument;

/// <summary>Le CV global du compte et la photo qu'il montre (l'originale ou la retouche choisie), s'il en a une.</summary>
public sealed record CvDocumentSource(CvDocument Document, CvImage? Photo);

public interface ICvDocumentSourceReader
{
    Task<CvDocumentSource?> Find(Guid userId, CancellationToken cancellationToken);
}