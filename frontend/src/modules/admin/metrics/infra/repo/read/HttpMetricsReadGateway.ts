import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { MetricsReadGateway } from "../../../gateway/read/MetricsReadGateway";
import type { BetaMetricsQuery } from "../../../models/BetaMetric";
import { METRICS_API_ROUTES } from "../api-routes/metrics-api-routes";
import {
  MetricsFactory,
  type BetaMetricsApiDto,
} from "../factory/MetricsFactory";

export class HttpMetricsReadGateway
  extends HttpProvider
  implements MetricsReadGateway
{
  async getBetaMetrics(query: BetaMetricsQuery, signal?: AbortSignal) {
    const dto = await this.getWithResult<BetaMetricsApiDto>({
      url: METRICS_API_ROUTES.beta(MetricsFactory.toApi(query, new Date())),
      signal,
    });
    return MetricsFactory.fromApi(dto);
  }
}
