namespace CvIa.Application.Admin.Queries.GetBetaMetrics;

/// <summary>Les indicateurs de la bêta : des nombres agrégés, aucun compte.</summary>
public sealed record BetaMetricsReadModel(IReadOnlyList<BetaMetricRow> Metrics);

/// <summary>Un indicateur.</summary>
/// <param name="Code">activation, conversion, repurchase, tailored_cvs_per_payer_month, link_read_failure, ai_cost_to_revenue,
/// time_to_first_pdf, referral ou satisfaction.</param>
/// <param name="Numerator">Ce qui est compté ; en micro-dollars pour le coût IA sur revenu.</param>
/// <param name="Denominator">Ce à quoi on le rapporte.</param>
/// <param name="Value">Une part (0,58 = 58 %), ou un nombre de CV par payeur et par mois ; <c>null</c> sans donnée.</param>
/// <param name="Target">La cible du PRD, à valider.</param>
/// <param name="Measured">Faux : aucune donnée source aujourd'hui.</param>
public sealed record BetaMetricRow(string Code, long? Numerator, long? Denominator, decimal? Value, decimal Target, bool Measured);