import type { BetaMetric, BetaMetricsQuery } from "../../models/BetaMetric";

export interface MetricsReadGateway {
  getBetaMetrics(
    query: BetaMetricsQuery,
    signal?: AbortSignal,
  ): Promise<BetaMetric[]>;
}
