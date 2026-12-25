using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing;

/// <summary>UC-080 : un moyen de paiement est rouvert.</summary>
public sealed record PaymentMethodOpened(string CountryCode, string Method, Guid? ActorId, DateTimeOffset OccurredAt) : IAdministrativeAction
{
    public string Action => "payment_method.opened";

    public string TargetId => $"{CountryCode}/{Method}";

    public IReadOnlyList<AuditedChange> Changes => [new("is_open", "false", "true")];

    public string? Reason => null;
}