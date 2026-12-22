namespace CvIa.Domain.Documents;

public interface ICvStyleRepository
{
    /// <summary>L'apparence mémorisée du compte, ou <c>null</c>.</summary>
    Task<CvStyle?> Find(Guid userId, CancellationToken cancellationToken);

    /// <summary>Insère un premier choix, ou écrit le nouveau avec la <c>version</c> lue (verrou optimiste).</summary>
    Task Save(CvStyle style, CancellationToken cancellationToken);

    /// <summary>Retire l'apparence lue par <see cref="Find"/> (UC-037).</summary>
    Task Delete(CvStyle style, CancellationToken cancellationToken);
}