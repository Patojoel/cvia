import { authCacheInvalidations } from "@/modules/auth/infra/api/authCacheInvalidations";
import { alertsCacheInvalidations } from "@/modules/candidate/alerts/infra/api/alertsCacheInvalidations";
import { applicationsCacheInvalidations } from "@/modules/candidate/applications/infra/api/applicationsCacheInvalidations";
import { creditsCacheInvalidations } from "@/modules/candidate/credits/infra/api/creditsCacheInvalidations";
import { cvsCacheInvalidations } from "@/modules/candidate/cvs/infra/api/cvsCacheInvalidations";
import { tailoredCvsCacheInvalidations } from "@/modules/candidate/cvs/infra/api/tailoredCvsCacheInvalidations";
import { documentsCacheInvalidations } from "@/modules/candidate/documents/infra/api/documentsCacheInvalidations";
import { jobSearchesCacheInvalidations } from "@/modules/candidate/job-searches/infra/api/jobSearchesCacheInvalidations";
import { offersCacheInvalidations } from "@/modules/candidate/offers/infra/api/offersCacheInvalidations";
import { portfolioCacheInvalidations } from "@/modules/candidate/portfolio/infra/api/portfolioCacheInvalidations";
import { sharingCacheInvalidations } from "@/modules/candidate/sharing/infra/api/sharingCacheInvalidations";

import type { CacheInvalidation } from "./invalidate-when";
import type { AppStartListening } from "./listener";

const ALL: readonly CacheInvalidation[] = [
  ...authCacheInvalidations,
  ...alertsCacheInvalidations,
  ...applicationsCacheInvalidations,
  ...creditsCacheInvalidations,
  ...cvsCacheInvalidations,
  ...tailoredCvsCacheInvalidations,
  ...documentsCacheInvalidations,
  ...jobSearchesCacheInvalidations,
  ...offersCacheInvalidations,
  ...portfolioCacheInvalidations,
  ...sharingCacheInvalidations,
];

/** Enregistre toutes les invalidations des modules sur le listener d'un store. */
export function registerCacheInvalidations(
  startListening: AppStartListening,
): void {
  for (const invalidation of ALL) invalidation.register(startListening);
}
