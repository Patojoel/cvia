namespace CvIa.Application.JobCatalog.Ports;

/// <summary>UC-120 : le passage de nuit, à la demande de l'exploitant.</summary>
public interface INightPass
{
    /// <summary>Un passage tout de suite, sans regarder l'heure.</summary>
    /// <returns><c>done</c>, <c>reading_off</c>, <c>already_running</c> ou <c>lock_lost</c>.</returns>
    Task<string> RunNow(CancellationToken cancellationToken);
}