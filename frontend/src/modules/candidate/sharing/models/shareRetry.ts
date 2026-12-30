import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

export type FailedShareAction =
  | { action: "save"; showsPhone: boolean; error: ErrorState }
  | { action: "close"; error: ErrorState };

export type ShareRetry =
  { action: "save"; showsPhone: boolean } | { action: "close" };

/** Ce que « Réessayer » refait, d'après ce qui est à l'écran maintenant. */
export const shareRetry = (
  failed: FailedShareAction | null,
  screen: {
    hasLink: boolean;
    isConfirming: boolean;
    phoneChoice: boolean | null;
  },
): ShareRetry | null => {
  if (!failed || !canRetry(failed.error)) return null;
  if (failed.action === "close")
    return screen.isConfirming ? { action: "close" } : null;
  // Sans lien, l'interrupteur ne fait que préparer : son dernier choix vaut.
  return {
    action: "save",
    showsPhone: screen.hasLink
      ? failed.showsPhone
      : (screen.phoneChoice ?? failed.showsPhone),
  };
};
