import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

/** Ce que l'écran du profil peut refaire après un échec. */
export type ProfileAction =
  { kind: "country"; code: string } | { kind: "export" };

/** Message en tête du profil : le résultat d'une action, ou son refus. */
export type ProfileNotice =
  | {
      tone: "success";
      id:
        | "pages.profile.googleLinkedNotice"
        | "pages.profile.countryChanged"
        | "pages.profile.exportDone";
    }
  | {
      tone: "error";
      error: Pick<ErrorState, "kind" | "code">;
      /** Absente au retour de Google : rien à refaire d'ici. */
      action?: ProfileAction;
    };

export const actionToRetry = (
  notice: ProfileNotice | null,
): ProfileAction | null =>
  notice?.tone === "error" && notice.action && canRetry(notice.error)
    ? notice.action
    : null;

/**
 * UC-013, UC-010 : au retour de Google, l'API revient sur le profil avec
 * `google=linked` ou `error=<CODE>`. Rien d'autre ne s'affiche.
 */
export const profileNoticeFrom = (
  params: URLSearchParams,
): ProfileNotice | null => {
  const code = params.get("error");
  if (code) return { tone: "error", error: { kind: "business", code } };
  if (params.get("google") === "linked")
    return { tone: "success", id: "pages.profile.googleLinkedNotice" };
  return null;
};
