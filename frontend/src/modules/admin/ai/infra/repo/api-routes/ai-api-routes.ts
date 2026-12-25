export const AI_API_ROUTES = {
  costs: (query: { from: string; to: string; groupBy: string }) =>
    `/admin/ai-costs?${new URLSearchParams(query).toString()}`,
  prompts: "/admin/prompts",
  activeVersion: (prompt: string) =>
    `/admin/prompts/${encodeURIComponent(prompt)}/active-version`,
} as const;
