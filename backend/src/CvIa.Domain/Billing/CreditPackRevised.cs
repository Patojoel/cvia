using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing;

/// <summary>UC-078 : seuls les champs changés sont dans <paramref name="Changes"/>.</summary>
public sealed record CreditPackRevised(Guid PackId, Guid? ActorId, IReadOnlyList<AuditedChange> Changes, DateTimeOffset OccurredAt)
    : IAdministrativeAction
{
    public string Action => "credit_pack.revised";

    public string TargetId => PackId.ToString();

    public string? Reason => null;
}