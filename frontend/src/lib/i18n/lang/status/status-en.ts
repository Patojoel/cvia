import type { statusFrLang } from "./status-fr";

export const statusEnLang: Record<keyof typeof statusFrLang, string> = {
  "status.degraded": "The service is slow. Some actions may take longer.",
};
