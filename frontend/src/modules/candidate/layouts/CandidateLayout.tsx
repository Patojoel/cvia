import { AppShell } from "@/components/app-shell";

import { candidateNavigation } from "../navigation/navigation.config";

/**
 * Espace candidat. L'utilisateur connecté, la déconnexion et le solde de
 * crédits (`headerActions`) se brancheront avec les modules Identity et Billing.
 */
export function CandidateLayout() {
  return <AppShell config={candidateNavigation} />;
}
