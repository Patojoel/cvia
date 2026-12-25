import { FocusShell } from "@/components/focus-shell";
import { useAccountLanguage } from "@/modules/auth/infra/ui/useAccountLanguage";

/**
 * Le premier CV (bienvenue, création, import), hors du tableau de bord : son
 * propre cadre, sans barre latérale ni onglets.
 */
export function FirstCvShell() {
  useAccountLanguage();
  return <FocusShell />;
}
