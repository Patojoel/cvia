import { AppShell } from "@/components/app-shell";
import { useAccountLanguage } from "@/modules/auth/infra/ui/useAccountLanguage";

import { useCandidateNavigation } from "../navigation/useCandidateNavigation";

/**
 * Espace candidat. L'interface suit la langue du compte (UC-007a) ; le lien
 * « Crédits » de la barre latérale porte le solde (UC-021).
 */
export function CandidateLayout() {
  useAccountLanguage();
  const navigation = useCandidateNavigation();
  return <AppShell config={navigation} />;
}
