import type { AppStartListening } from "@/app/store/listener";

import { adminAccountsCacheInvalidations } from "../accounts/infra/api/accountsCacheInvalidations";
import { adminAiCacheInvalidations } from "../ai/infra/api/aiCacheInvalidations";
import { adminBillingCacheInvalidations } from "../billing/infra/api/billingCacheInvalidations";

/** Les invalidations de l'espace admin, branchées quand son code arrive. */
export function registerAdminInvalidations(
  startListening: AppStartListening,
): void {
  for (const invalidation of [
    ...adminAccountsCacheInvalidations,
    ...adminAiCacheInvalidations,
    ...adminBillingCacheInvalidations,
  ])
    invalidation.register(startListening);
}
