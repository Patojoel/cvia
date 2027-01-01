import type { Announce } from "@/app/store/announce-when";
import type { AppStartListening } from "@/app/store/listener";

import { adminAccountsSuccesses } from "../accounts/infra/api/accountsSuccesses";
import { adminAiSuccesses } from "../ai/infra/api/aiSuccesses";
import { adminBillingSuccesses } from "../billing/infra/api/billingSuccesses";
import { adminCatalogSuccesses } from "../catalog/infra/api/catalogSuccesses";

/** Les annonces de succès de l'espace admin, branchées quand son code arrive. */
export function registerAdminSuccesses(
  startListening: AppStartListening,
  announce: Announce,
): void {
  for (const success of [
    ...adminAccountsSuccesses,
    ...adminAiSuccesses,
    ...adminBillingSuccesses,
    ...adminCatalogSuccesses,
  ])
    success.register(startListening, announce);
}
