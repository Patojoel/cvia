namespace CvIa.Domain.Documents;

public interface ICvLayoutRepository
{
    /// <summary>Le choix mémorisé du compte, ou <c>null</c>.</summary>
    Task<CvLayout?> Find(Guid userId, CancellationToken cancellationToken);

    /// <summary>Insère un premier choix, ou écrit le nouveau avec la <c>version</c> lue (verrou optimiste).</summary>
    Task Save(CvLayout layout, CancellationToken cancellationToken);

    /// <summary>Retire le choix lu par <see cref="Find"/> (UC-037).</summary>
    Task Delete(CvLayout layout, CancellationToken cancellationToken);
}