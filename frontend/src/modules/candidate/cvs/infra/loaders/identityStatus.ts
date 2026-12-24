import type { AppStore } from "@/app/store/create-store";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { isIdentityComplete } from "../../models/firstCvFlow";
import { cvsApi } from "../api/cvsApi";

export type IdentityStatus = "known" | "missing" | "unknown";

/**
 * UC-038 R1 : l'identité est connue avec un CV global, ou dans le brouillon.
 * Dans le doute (hors ligne, API en panne), `unknown` : on ne bloque jamais
 * l'application.
 */
export async function identityStatus(
  store: Pick<AppStore, "dispatch">,
): Promise<IdentityStatus> {
  const cv = store.dispatch(cvsApi.endpoints.getMyGlobalCv.initiate());
  try {
    await cv.unwrap();
    return "known";
  } catch (error: unknown) {
    if ((error as ErrorState | undefined)?.kind !== "notFound")
      return "unknown";
  } finally {
    cv.unsubscribe();
  }

  const draft = store.dispatch(cvsApi.endpoints.getMyCvDraft.initiate());
  try {
    const { document } = await draft.unwrap();
    return isIdentityComplete(document) ? "known" : "missing";
  } catch {
    return "unknown";
  } finally {
    draft.unsubscribe();
  }
}
