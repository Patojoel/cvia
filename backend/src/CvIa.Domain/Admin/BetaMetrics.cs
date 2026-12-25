namespace CvIa.Domain.Admin;

/// <summary>Les nombres agrégés d'une période, dont les indicateurs se déduisent.</summary>
/// <param name="Registered">Inscrits dans la période.</param>
/// <param name="Activated">Parmi eux, ceux qui ont un CV global.</param>
/// <param name="Converted">Parmi eux, ceux qui ont rechargé au moins une fois.</param>
/// <param name="Referred">Parmi eux, ceux qui ont donné le code d'un parrain.</param>
/// <param name="FirstTimePayers">Comptes dont le premier paiement confirmé est dans la période.</param>
/// <param name="Repurchasers">Parmi eux, ceux qui ont rechargé à nouveau dans les 60 jours.</param>
/// <param name="TailoredCvs">CV adaptés prêts, créés dans la période par des payeurs.</param>
/// <param name="Payers">Comptes qui ont payé avant la fin de la période.</param>
/// <param name="FinishedLinkReadings">Lectures de liens terminées dans la période.</param>
/// <param name="FailedLinkReadings">Parmi elles, les échecs.</param>
public sealed record BetaCounts(
    int Registered, int Activated, int Converted, int Referred, int FirstTimePayers, int Repurchasers, int TailoredCvs, int Payers,
    int FinishedLinkReadings, int FailedLinkReadings);

/// <summary>
/// Un indicateur et sa cible. <see cref="Value"/> est une part (0,58 = 58 %), sauf les CV par payeur et par mois ; <c>null</c> si rien ne
/// permet de la calculer.
/// </summary>
public sealed record BetaMetric(string Code, long? Numerator, long? Denominator, decimal? Value, decimal Target, bool IsMeasured);

/// <summary>UC-085 : les indicateurs du PRD §13 ; leurs cibles à 6 mois sont à valider (R2).</summary>
public static class BetaMetrics
{
    private const decimal DaysPerMonth = 30;

    public static IReadOnlyList<BetaMetric> From(
        BetaCounts counts, long? aiCostUsdMicros, IReadOnlyList<Revenue> revenue, TimeSpan period)
    {
        ArgumentNullException.ThrowIfNull(counts);
        ArgumentNullException.ThrowIfNull(revenue);
        var months = (decimal)period.TotalDays / DaysPerMonth;
        return
        [
            Share("activation", counts.Activated, counts.Registered, 0.60m),
            Share("conversion", counts.Converted, counts.Registered, 0.10m),
            Share("repurchase", counts.Repurchasers, counts.FirstTimePayers, 0.35m),
            new("tailored_cvs_per_payer_month", counts.TailoredCvs, counts.Payers,
                counts.Payers == 0 ? null : Math.Round(counts.TailoredCvs / (decimal)counts.Payers / months, 4), 3m, IsMeasured: true),
            Share("link_read_failure", counts.FailedLinkReadings, counts.FinishedLinkReadings, 0.30m),
            CostShare(aiCostUsdMicros, revenue),
            Share("referral", counts.Referred, counts.Registered, 0.20m),
            // Cibles : 10 minutes, note de 4,2 sur 5 (R3, Q15).
            new("time_to_first_pdf", null, null, null, 10m, IsMeasured: false),
            new("satisfaction", null, null, null, 4.2m, IsMeasured: false),
        ];
    }

    private static BetaMetric Share(string code, int numerator, int denominator, decimal target) =>
        new(code, numerator, denominator, denominator == 0 ? null : Math.Round(numerator / (decimal)denominator, 4), target, IsMeasured: true);

    // Numérateur et dénominateur en micro-dollars ; le dénominateur est inconnu si une devise n'a pas de taux.
    private static BetaMetric CostShare(long? costUsdMicros, IReadOnlyList<Revenue> revenue)
    {
        long? revenueUsdMicros = revenue.All(r => r.MinorPerUsd is not null)
            ? (long)Math.Round(revenue.Sum(r => r.AmountMinor * 1_000_000m / r.MinorPerUsd!.Value))
            : null;
        return new("ai_cost_to_revenue", costUsdMicros, revenueUsdMicros, costUsdMicros is { } cost ? CostToRevenue.Ratio(cost, revenue) : null, 0.30m, IsMeasured: true);
    }
}