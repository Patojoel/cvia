import { api, gatewayQuery } from "@/app/store/api";

import type { BetaMetric, BetaMetricsQuery } from "../../models/BetaMetric";

export const adminMetricsApi = api.injectEndpoints({
  endpoints: (build) => ({
    getBetaMetrics: build.query<BetaMetric[], BetaMetricsQuery>({
      queryFn: gatewayQuery(({ admin }, query, signal) =>
        admin.metrics.metricsReadGateway.getBetaMetrics(query, signal),
      ),
    }),
  }),
});

export const { useGetBetaMetricsQuery } = adminMetricsApi;
