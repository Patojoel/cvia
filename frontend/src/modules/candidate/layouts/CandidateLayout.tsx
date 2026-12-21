import { AppShell } from "@/components/app-shell";
import { useAccountLanguage } from "@/modules/auth/infra/ui/useAccountLanguage";

import { candidateNavigation } from "../navigation/navigation.config";

/**
 * Espace candidat. L'interface suit la langue du compte (UC-007a). Le solde de
 * crédits (`headerActions`) se branchera avec le module Billing.
 */
export function CandidateLayout() {
  useAccountLanguage();
  return <AppShell config={candidateNavigation} />;
}
