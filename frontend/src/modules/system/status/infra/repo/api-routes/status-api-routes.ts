import { API_ORIGIN } from "@/app/config/env";

/** `/health` est hors du préfixe `/api/v1` : URL absolue. */
export const statusApiRoutes = {
  health: `${API_ORIGIN}/health`,
} as const;
