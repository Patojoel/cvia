using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing;

/// <summary>UC-079.</summary>
public sealed record CreditPackPutOnSale(Guid PackId, Guid? ActorId, DateTimeOffset OccurredAt) : IAdministrativeAction
{
    public string Action => "credit_pack.put_on_sale";

    public string TargetId => PackId.ToString();

    public IReadOnlyList<AuditedChange> Changes => [new("is_on_sale", "false", "true")];

    public string? Reason => null;
}