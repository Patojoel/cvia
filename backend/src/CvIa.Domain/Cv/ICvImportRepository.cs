namespace CvIa.Domain.Cv;

public interface ICvImportRepository
{
    /// <summary>L'import du compte, ou <c>null</c> s'il n'existe pas ou appartient à un autre compte.</summary>
    Task<CvImport?> Find(Guid userId, Guid importId, CancellationToken cancellationToken);

    Task Add(CvImport import, CancellationToken cancellationToken);
}