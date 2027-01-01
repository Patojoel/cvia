namespace CvIa.Domain.JobCatalog;

/// <summary>
/// Ce qui se compare avec la même annonce lue ailleurs. <c>Fingerprint</c> : celle du poste qu'elle décrit aujourd'hui, pas ses anciennes.
/// </summary>
public sealed record KeptPosting(string Fingerprint, PostingContact? Contact);

/// <summary>Les annonces de notre base. Des annonces publiques, sans propriétaire.</summary>
public interface ICatalogPostingRepository
{
    /// <summary>L'administrateur l'a retirée depuis ce jour : elle ne revient pas.</summary>
    Task<bool> IsRemoved(string fingerprint, DateOnly since, CancellationToken cancellationToken);

    Task<Guid?> FindByFingerprint(string fingerprint, CancellationToken cancellationToken);

    Task<KeptPosting> Get(Guid id, CancellationToken cancellationToken);

    Task Add(Guid id, CatalogPosting posting, IReadOnlyList<string> searchWords, DateOnly addedOn, CancellationToken cancellationToken);

    /// <summary>
    /// Remplace l'annonce par ce que sa page dit maintenant, et ajoute l'empreinte sans effacer les anciennes. Une date de parution connue
    /// reste. Le contact se garde à part.
    /// </summary>
    Task Replace(Guid id, CatalogPosting posting, IReadOnlyList<string> searchWords, CancellationToken cancellationToken);

    /// <summary>
    /// UC-121 R12 : ceux qui ont obtenu cette annonce ont aussi celle que sa page décrit maintenant, sous une autre empreinte.
    /// </summary>
    Task CarryObtained(Guid id, string fingerprint, CancellationToken cancellationToken);

    Task SaveContact(Guid id, PostingContact? contact, CancellationToken cancellationToken);

    Task AddFingerprint(Guid id, string fingerprint, CancellationToken cancellationToken);

    Task Remove(Guid id, CancellationToken cancellationToken);

    Task AddTrades(Guid id, IReadOnlyList<string> tradeCodes, CancellationToken cancellationToken);
}