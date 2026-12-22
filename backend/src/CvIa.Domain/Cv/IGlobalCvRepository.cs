namespace CvIa.Domain.Cv;

public interface IGlobalCvRepository
{
    /// <summary>Le CV global du compte, ou <c>null</c>.</summary>
    Task<GlobalCv?> FindOfOwner(Guid userId, CancellationToken cancellationToken);

    Task<bool> Exists(Guid userId, CancellationToken cancellationToken);

    /// <summary>Insère un nouveau CV, ou écrit le contenu avec la <c>version</c> lue (verrou optimiste).</summary>
    Task Save(GlobalCv cv, CancellationToken cancellationToken);

    /// <summary>Retire le CV lu par <see cref="FindOfOwner"/> avec sa <c>version</c> (verrou optimiste), et publie ses événements.</summary>
    Task Delete(GlobalCv cv, CancellationToken cancellationToken);
}