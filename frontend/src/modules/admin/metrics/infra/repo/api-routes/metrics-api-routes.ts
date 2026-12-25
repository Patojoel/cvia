export const METRICS_API_ROUTES = {
  beta: (query: Record<string, string>) =>
    `/admin/beta-metrics?${new URLSearchParams(query).toString()}`,
} as const;
