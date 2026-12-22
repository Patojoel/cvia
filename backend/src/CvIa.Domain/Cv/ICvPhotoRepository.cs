namespace CvIa.Domain.Cv;

public interface ICvPhotoRepository
{
    /// <summary>La photo du compte, ou <c>null</c>.</summary>
    Task<CvPhoto?> Find(Guid userId, CancellationToken cancellationToken);

    /// <summary>Insère une nouvelle photo, ou écrit les changements avec la <c>version</c> lue (verrou optimiste).</summary>
    Task Save(CvPhoto photo, CancellationToken cancellationToken);

    /// <summary>Retire la photo et sa retouche.</summary>
    Task Delete(CvPhoto photo, CancellationToken cancellationToken);
}