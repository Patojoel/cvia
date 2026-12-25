import type { StatPeriod } from "../../models/period";

import type { AiUsage } from "./AiUsage";

export const COST_GROUPS = [
  "action",
  "model",
  "prompt_version",
  "country",
  "language",
] as const;

export type CostGroup = (typeof COST_GROUPS)[number];

export const COST_PERIODS = [
  "7d",
  "30d",
  "month",
] as const satisfies readonly StatPeriod[];

export interface AiCostsQuery {
  period: StatPeriod;
  groupBy: CostGroup;
}

export interface AiCostLine extends AiUsage {
  /** `null` : sans compte (supprimé) ou sans valeur. */
  key: string | null;
  unknownCostCalls: number;
}

export interface Revenue {
  currency: string;
  amountMinor: number;
  /** `null` : le taux du dollar n'est pas réglé (UC-081). */
  minorPerUsd: number | null;
}

/** Le tableau des coûts IA (UC-083) ; aucun compte n'y est nommé. */
export interface AiCosts {
  lines: AiCostLine[];
  totals: Omit<AiCostLine, "key">;
  revenue: Revenue[];
  costToRevenueRatio: number | null;
}

/** PRD §13 : le coût de l'IA reste sous 30 % du revenu. */
export const COST_TO_REVENUE_TARGET = 0.3;

export const isCostGroup = (value: string): value is CostGroup =>
  (COST_GROUPS as readonly string[]).includes(value);

/** La part du coût connu prise par une ligne, de 0 à 1. */
export const costShare = (
  line: AiCostLine,
  totals: AiCosts["totals"],
): number =>
  totals.knownCostUsdMicros === 0
    ? 0
    : line.knownCostUsdMicros / totals.knownCostUsdMicros;

/** Pourquoi le ratio manque : rien à diviser, un taux à régler, ou des coûts inconnus. */
export function ratioIssue(
  costs: AiCosts,
): "noRevenue" | "noRate" | "noCost" | null {
  if (costs.totals.calls > 0 && costs.totals.actionsWithKnownCost === 0)
    return "noCost";
  if (costs.costToRevenueRatio !== null) return null;
  return costs.revenue.some((r) => r.minorPerUsd === null)
    ? "noRate"
    : "noRevenue";
}
