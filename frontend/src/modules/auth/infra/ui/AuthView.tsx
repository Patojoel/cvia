import { useIsMobile } from "@/shared/hooks/use-mobile";

import { useAuthFlow } from "./components/useAuthFlow";
import { AuthDesktopLayout } from "./layouts/AuthDesktopLayout";
import { AuthMobileLayout } from "./layouts/AuthMobileLayout";

/**
 * Écran de connexion : photo plein écran et panneau du bas sur mobile,
 * écran partagé sur ordinateur. L'étape vit dans l'URL, donc passer d'une
 * mise en page à l'autre (rotation, fenêtre redimensionnée) la garde.
 */
export function AuthView() {
  const flow = useAuthFlow();
  return useIsMobile() ? (
    <AuthMobileLayout flow={flow} />
  ) : (
    <AuthDesktopLayout flow={flow} />
  );
}
