using CvIa.Domain.Shared;

namespace CvIa.Domain.Identity;

/// <summary>UC-070 : le rôle admin est accordé au compte.</summary>
public sealed record AdminRoleGranted(Guid UserId, Guid? ActorId, DateTimeOffset OccurredAt) : IAdministrativeAction
{
    public string Action => "admin_role.granted";

    public string TargetId => UserId.ToString();

    public IReadOnlyList<AuditedChange> Changes => [new("is_admin", "false", "true")];

    public string? Reason => null;
}