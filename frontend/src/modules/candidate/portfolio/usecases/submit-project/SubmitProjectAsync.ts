import { createAction } from "@reduxjs/toolkit";

import type { AppDispatch } from "@/app/store/create-store";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { addPortfolioImageAsync } from "../add-portfolio-image/AddPortfolioImageAsync";
import { savePortfolioProjectAsync } from "../save-portfolio-project/SavePortfolioProjectAsync";
import type { SubmitProjectCommand } from "./SubmitProjectCommand";
import type { SubmitProjectResponse } from "./SubmitProjectResponse";

export type PhotoOutcome = "sending" | "sent" | "failed" | "unreadable";

export interface SubmitProjectHooks {
  /** Réduit la photo sur le téléphone ; rejette si elle ne se lit pas. */
  reduce: (file: Blob) => Promise<Blob>;
  onSaved?: () => void;
  onPhoto?: (photoId: string, outcome: PhotoOutcome) => void;
}

/** La réalisation est là, avec toutes ses photos : le moment de l'annoncer. */
export const projectSubmitted = createAction(
  "portfolio/projectSubmitted",
  (intent: SubmitProjectCommand["intent"]) => ({
    payload: intent,
    meta: { arg: { intent } },
  }),
);

/**
 * UC-116 R4 et R5 : la réalisation d'abord, puis les photos une par une (réseau
 * instable). Une photo en échec n'efface rien : elle reste à renvoyer, et son
 * id renvoyé ne l'ajoute qu'une fois.
 */
export const submitProjectAsync =
  (
    { project, intent, photos, otherFailed }: SubmitProjectCommand,
    { reduce, onSaved, onPhoto }: SubmitProjectHooks,
  ) =>
  async (dispatch: AppDispatch): Promise<SubmitProjectResponse> => {
    const saved = await dispatch(savePortfolioProjectAsync(project));
    if (savePortfolioProjectAsync.rejected.match(saved))
      return {
        status: "refused",
        error: saved.payload ?? { kind: "unknown" },
      };
    onSaved?.();

    let failed = 0;
    let error: ErrorState | null = null;
    for (const photo of photos) {
      onPhoto?.(photo.id, "sending");
      let image: Blob;
      try {
        image = await reduce(photo.file);
      } catch {
        onPhoto?.(photo.id, "unreadable");
        continue;
      }
      const sent = await dispatch(
        addPortfolioImageAsync({
          projectId: project.projectId,
          imageId: photo.id,
          image,
        }),
      );
      if (addPortfolioImageAsync.rejected.match(sent)) {
        failed += 1;
        error = sent.payload ?? { kind: "unknown" };
        onPhoto?.(photo.id, "failed");
      } else onPhoto?.(photo.id, "sent");
    }

    if (failed + otherFailed === 0) dispatch(projectSubmitted(intent));
    return { status: "saved", failed, error };
  };
