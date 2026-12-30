import { useSearchParams } from "react-router-dom";

import {
  applyResumeHref,
  readApplyResume,
  withApplyResume,
} from "../../../models/applyResume";

/** Un écran atteint depuis le parcours pour postuler : comment y revenir. */
export function useApplyResume() {
  const [search] = useSearchParams();
  const resume = readApplyResume(search);
  return {
    href: resume ? applyResumeHref(resume) : null,
    /** Relaie le retour vers un autre écran. */
    keep: (to: string) => withApplyResume(to, resume),
  };
}

export type ApplyResumeBehavior = ReturnType<typeof useApplyResume>;
