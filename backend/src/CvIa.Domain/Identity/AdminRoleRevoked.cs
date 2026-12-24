using CvIa.Domain.Shared;

namespace CvIa.Domain.Identity;

/// <summary>UC-071 : le rôle admin est retiré au compte.</summary>
public sealed record AdminRoleRevoked(Guid UserId, Guid? ActorId, DateTimeOffset OccurredAt) : IAdministrativeAction
{
    public string Action => "admin_role.revoked";

    public string TargetId => UserId.ToString();

    public IReadOnlyList<AuditedChange> Changes => [new("is_admin", "true", "false")];

    public string? Reason => null;
}