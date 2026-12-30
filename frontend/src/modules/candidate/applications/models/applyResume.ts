import { candidatePaths, GLOBAL_CV_CHOICE } from "../../routes/candidateRoutes";
import { APPLY_STEPS, type ApplyStep } from "./applyFlow";

/** D'où l'on vient quand on quitte le parcours pour corriger un CV ou une lettre. */
export interface ApplyResume {
  offerId: string;
  /** `null` : le CV global. */
  tailoredCvId: string | null;
  step: ApplyStep;
}

/** Ajoute le retour au parcours à l'adresse d'un écran ; sans lui, rien ne change. */
export const withApplyResume = (
  href: string,
  resume: ApplyResume | null,
): string => {
  if (!resume) return href;
  const params = new URLSearchParams({
    apply: resume.step,
    applyOffer: resume.offerId,
    applyCv: resume.tailoredCvId ?? GLOBAL_CV_CHOICE,
  });
  return `${href}${href.includes("?") ? "&" : "?"}${params.toString()}`;
};

export const readApplyResume = (
  search: URLSearchParams,
): ApplyResume | null => {
  const step = APPLY_STEPS.find((known) => known === search.get("apply"));
  const offerId = search.get("applyOffer");
  const cv = search.get("applyCv");
  if (!step || !offerId || !cv) return null;
  return { offerId, step, tailoredCvId: cv === GLOBAL_CV_CHOICE ? null : cv };
};

export const applyResumeHref = ({
  offerId,
  tailoredCvId,
  step,
}: ApplyResume): string =>
  candidatePaths.applyStep(offerId, tailoredCvId, step);
