import type { CvDocument } from "./CvDocument";

/** UC-035 : le CV global, et sa version (à renvoyer pour l'enregistrer). */
export interface GlobalCv {
  id: string;
  document: CvDocument;
  version: number;
  updatedAt: string;
}

/** UC-031 : le brouillon du parcours ; `updatedAt` nul s'il n'a pas commencé. */
export interface CvDraft {
  document: CvDocument;
  step: string;
  updatedAt: string | null;
}
