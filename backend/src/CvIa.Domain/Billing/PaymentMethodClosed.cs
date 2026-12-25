using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing;

/// <summary>UC-080 : un moyen de paiement est fermé.</summary>
public sealed record PaymentMethodClosed(string CountryCode, string Method, Guid? ActorId, DateTimeOffset OccurredAt) : IAdministrativeAction
{
    public string Action => "payment_method.closed";

    public string TargetId => $"{CountryCode}/{Method}";

    public IReadOnlyList<AuditedChange> Changes => [new("is_open", "true", "false")];

    public string? Reason => null;
}