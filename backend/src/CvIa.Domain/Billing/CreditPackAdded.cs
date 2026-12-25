using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing;

/// <summary>UC-077.</summary>
public sealed record CreditPackAdded(Guid PackId, Guid? ActorId, IReadOnlyList<AuditedChange> Changes, DateTimeOffset OccurredAt)
    : IAdministrativeAction
{
    public string Action => "credit_pack.added";

    public string TargetId => PackId.ToString();

    public string? Reason => null;
}