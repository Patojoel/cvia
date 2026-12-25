namespace CvIa.Domain.Admin;

/// <summary>Le revenu confirmé dans une devise, avec ses unités mineures pour 1 USD si le taux est réglé.</summary>
public sealed record Revenue(string Currency, long AmountMinor, long? MinorPerUsd);

/// <summary>UC-083 R2, Q13 : le coût IA rapporté au revenu, les deux en dollars.</summary>
public static class CostToRevenue
{
    private const decimal MicrosPerUsd = 1_000_000m;

    /// <summary><c>null</c> sans revenu, ou si une devise encaissée n'a pas de taux : un ratio faux vaut moins que pas de ratio.</summary>
    public static decimal? Ratio(long costUsdMicros, IReadOnlyList<Revenue> revenue)
    {
        ArgumentNullException.ThrowIfNull(revenue);
        if (revenue.Any(r => r.MinorPerUsd is null))
        {
            return null;
        }

        var usd = revenue.Sum(r => (decimal)r.AmountMinor / r.MinorPerUsd!.Value);
        return usd == 0 ? null : Math.Round(costUsdMicros / MicrosPerUsd / usd, 4);
    }
}