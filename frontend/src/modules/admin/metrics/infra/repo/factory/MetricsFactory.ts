import type { components } from "@/shared/api/openapi";

import { periodRange } from "../../../../models/period";
import {
  isMetricCode,
  type BetaMetric,
  type BetaMetricsQuery,
} from "../../../models/BetaMetric";

export type BetaMetricsApiDto = components["schemas"]["BetaMetricsReadModel"];

export const MetricsFactory = {
  toApi: (
    { period, countryCode, language }: BetaMetricsQuery,
    now: Date,
  ): Record<string, string> => ({
    ...periodRange(period, now),
    ...(countryCode && { countryCode }),
    ...(language && { language }),
  }),

  /** Un indicateur que cette version du front ne sait pas nommer est laissé de côté. */
  fromApi: (dto: BetaMetricsApiDto): BetaMetric[] =>
    dto.metrics.flatMap((metric) =>
      isMetricCode(metric.code) ? [{ ...metric, code: metric.code }] : [],
    ),
};
