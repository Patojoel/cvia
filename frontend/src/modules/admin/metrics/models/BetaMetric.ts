import type { StatPeriod } from "../../models/period";

export const METRIC_CODES = [
  "activation",
  "conversion",
  "repurchase",
  "tailored_cvs_per_payer_month",
  "link_read_failure",
  "ai_cost_to_revenue",
  "referral",
  "time_to_first_pdf",
  "satisfaction",
] as const;

export type MetricCode = (typeof METRIC_CODES)[number];

export const METRIC_PERIODS = [
  "7d",
  "30d",
  "12m",
] as const satisfies readonly StatPeriod[];

export type MetricLanguage = "fr" | "en";

export interface BetaMetricsQuery {
  period: StatPeriod;
  /** `null` : tous les pays, toutes les langues. */
  countryCode: string | null;
  language: MetricLanguage | null;
}

/** Un indicateur de la bêta (UC-085) et sa cible du PRD, à valider. */
export interface BetaMetric {
  code: MetricCode;
  numerator: number | null;
  denominator: number | null;
  /** Une part (0,58 = 58 %), ou des CV par payeur et par mois. */
  value: number | null;
  target: number;
  measured: boolean;
}

/** Ici, moins c'est mieux : la cible est un maximum. */
const MAXIMUMS: readonly MetricCode[] = [
  "link_read_failure",
  "ai_cost_to_revenue",
  "time_to_first_pdf",
];

export const isMetricCode = (value: string): value is MetricCode =>
  (METRIC_CODES as readonly string[]).includes(value);

export const targetIsMaximum = (code: MetricCode): boolean =>
  MAXIMUMS.includes(code);

/** Tous les indicateurs mesurés sont des parts, sauf celui-ci. */
export const isShare = (code: MetricCode): boolean =>
  code !== "tailored_cvs_per_payer_month";

/** La cible est-elle atteinte ? `null` : rien à comparer. */
export function reachesTarget(metric: BetaMetric): boolean | null {
  if (metric.value === null) return null;
  return targetIsMaximum(metric.code)
    ? metric.value < metric.target
    : metric.value >= metric.target;
}
