using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing;

/// <summary>UC-078 R3 : le pack mis en avant d'un pays a changé. <paramref name="PackId"/> : le nouveau, ou l'ancien s'il n'y en a plus.</summary>
public sealed record CreditPackFeatured(Guid PackId, Guid? ActorId, IReadOnlyList<AuditedChange> Changes, DateTimeOffset OccurredAt)
    : IAdministrativeAction
{
    public string Action => "credit_pack.featured";

    public string TargetId => PackId.ToString();

    public string? Reason => null;
}