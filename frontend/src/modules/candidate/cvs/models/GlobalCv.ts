import type { CvDocument } from "./CvDocument";

/** Les conseils connus de ce front ; un code nouveau devient `other`. */
export const SCORE_TIPS = [
  "COMPLETE_IDENTITY",
  "ADD_SUMMARY",
  "LENGTHEN_SUMMARY",
  "ADD_EXPERIENCE",
  "DETAIL_MISSIONS",
  "QUANTIFY_ACHIEVEMENT",
  "ADD_EDUCATION",
  "ADD_SKILLS",
  "ADD_LANGUAGE_LEVEL",
  "ADD_PROJECT",
  "TAILOR_TO_EACH_OFFER",
  "PROOFREAD",
  "KEEP_IT_SHORT",
] as const;

export type ScoreTip = (typeof SCORE_TIPS)[number] | "other";

/** UC-035 : le CV global, sa version (à renvoyer pour l'enregistrer) et son score. */
export interface GlobalCv {
  id: string;
  document: CvDocument;
  version: number;
  updatedAt: string;
  score: { value: number; tips: ScoreTip[] };
}

/** UC-031 : le brouillon du parcours ; `updatedAt` nul s'il n'a pas commencé. */
export interface CvDraft {
  document: CvDocument;
  step: string;
  updatedAt: string | null;
}
