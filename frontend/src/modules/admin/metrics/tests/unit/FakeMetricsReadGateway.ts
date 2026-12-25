import type { MetricsReadGateway } from "../../gateway/read/MetricsReadGateway";
import type { BetaMetric, BetaMetricsQuery } from "../../models/BetaMetric";

export class FakeMetricsReadGateway implements MetricsReadGateway {
  metrics: BetaMetric[] = [];
  queries: BetaMetricsQuery[] = [];

  async getBetaMetrics(query: BetaMetricsQuery) {
    this.queries.push(query);
    return this.metrics;
  }
}
