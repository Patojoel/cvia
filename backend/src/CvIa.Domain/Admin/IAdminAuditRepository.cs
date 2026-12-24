namespace CvIa.Domain.Admin;

/// <summary>UC-073 R2 : le journal ne s'écrit qu'en ajout. Aucune lecture, modification ni suppression ici.</summary>
public interface IAdminAuditRepository
{
    Task Add(AdminAuditEntry entry, CancellationToken cancellationToken);
}