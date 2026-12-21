import { authCacheInvalidations } from "@/modules/auth/infra/api/authCacheInvalidations";
import { creditsCacheInvalidations } from "@/modules/candidate/credits/infra/api/creditsCacheInvalidations";

import type { CacheInvalidation } from "./invalidate-when";
import type { AppStartListening } from "./listener";

const ALL: readonly CacheInvalidation[] = [
  ...authCacheInvalidations,
  ...creditsCacheInvalidations,
];

/** Enregistre toutes les invalidations des modules sur le listener d'un store. */
export function registerCacheInvalidations(
  startListening: AppStartListening,
): void {
  for (const invalidation of ALL) invalidation.register(startListening);
}
