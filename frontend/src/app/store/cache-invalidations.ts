import { authCacheInvalidations } from "@/modules/auth/infra/api/authCacheInvalidations";
import { applicationsCacheInvalidations } from "@/modules/candidate/applications/infra/api/applicationsCacheInvalidations";
import { creditsCacheInvalidations } from "@/modules/candidate/credits/infra/api/creditsCacheInvalidations";
import { cvsCacheInvalidations } from "@/modules/candidate/cvs/infra/api/cvsCacheInvalidations";
import { tailoredCvsCacheInvalidations } from "@/modules/candidate/cvs/infra/api/tailoredCvsCacheInvalidations";
import { documentsCacheInvalidations } from "@/modules/candidate/documents/infra/api/documentsCacheInvalidations";
import { offersCacheInvalidations } from "@/modules/candidate/offers/infra/api/offersCacheInvalidations";

import type { CacheInvalidation } from "./invalidate-when";
import type { AppStartListening } from "./listener";

const ALL: readonly CacheInvalidation[] = [
  ...authCacheInvalidations,
  ...applicationsCacheInvalidations,
  ...creditsCacheInvalidations,
  ...cvsCacheInvalidations,
  ...tailoredCvsCacheInvalidations,
  ...documentsCacheInvalidations,
  ...offersCacheInvalidations,
];

/** Enregistre toutes les invalidations des modules sur le listener d'un store. */
export function registerCacheInvalidations(
  startListening: AppStartListening,
): void {
  for (const invalidation of ALL) invalidation.register(startListening);
}
