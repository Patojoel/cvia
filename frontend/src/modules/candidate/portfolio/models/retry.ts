import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

export type AddressAction = "publish" | "settings" | "remove" | "addToCv";

export interface FailedAddressAction {
  action: AddressAction;
  error: ErrorState;
}

/** L'action sur l'adresse à reproposer, si l'écran la permet encore. */
export const addressRetry = (
  failed: FailedAddressAction | null,
  screen: { canPublish: boolean; isAsking: boolean; canAddToCv: boolean },
): AddressAction | null => {
  if (!failed || !canRetry(failed.error)) return null;
  const isAllowed: Record<AddressAction, boolean> = {
    publish: screen.canPublish,
    settings: screen.canPublish,
    // Un retrait ne se relance que sous sa confirmation.
    remove: screen.isAsking,
    addToCv: screen.canAddToCv,
  };
  return isAllowed[failed.action] ? failed.action : null;
};

export type ProjectTarget =
  { kind: "send" } | { kind: "image"; imageId: string } | { kind: "delete" };

export interface FailedProjectAction {
  target: ProjectTarget;
  error: ErrorState;
}

/** L'action sur une réalisation à reproposer, si sa cible est encore là. */
export const projectRetry = (
  failed: FailedProjectAction | null,
  screen: { isAsking: boolean; savedImageIds: readonly string[] },
): ProjectTarget | null => {
  if (!failed || !canRetry(failed.error)) return null;
  const { target } = failed;
  if (target.kind === "delete" && !screen.isAsking) return null;
  if (target.kind === "image" && !screen.savedImageIds.includes(target.imageId))
    return null;
  return target;
};
