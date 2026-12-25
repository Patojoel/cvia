using System.Globalization;

using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing;

/// <summary>Q13 : le taux de change d'une devise a été réglé.</summary>
public sealed record UsdExchangeRateSet(string Currency, long? Before, long After, Guid? ActorId, DateTimeOffset OccurredAt)
    : IAdministrativeAction
{
    public string Action => "currency.usd_rate_set";

    public string TargetId => Currency;

    public IReadOnlyList<AuditedChange> Changes =>
        [new("minor_per_usd", Before?.ToString(CultureInfo.InvariantCulture), After.ToString(CultureInfo.InvariantCulture))];

    public string? Reason => null;
}