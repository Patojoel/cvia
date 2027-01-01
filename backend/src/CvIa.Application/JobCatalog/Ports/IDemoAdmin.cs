namespace CvIa.Application.JobCatalog.Ports;

/// <summary>Un compte administrateur, pour les essais de démonstration ; <c>null</c> s'il n'y en a pas.</summary>
public interface IDemoAdmin
{
    Task<Guid?> Find(CancellationToken cancellationToken);
}