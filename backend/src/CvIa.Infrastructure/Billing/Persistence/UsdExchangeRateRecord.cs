namespace CvIa.Infrastructure.Billing.Persistence;

/// <summary>Le taux d'une devise (Q13). Donnée de référence, sans <c>user_id</c>.</summary>
internal sealed class UsdExchangeRateRecord
{
    public string Currency { get; set; } = "";
    public long MinorPerUsd { get; set; }
    public DateTimeOffset SetAt { get; set; }
    public int Version { get; set; }
}