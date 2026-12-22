import type { UnsavedCv } from "../../models/cvEditing";

const unsavedKey = (cvId: string) => `cv-ia:unsaved-cv:${cvId}`;
const improveLaterKey = (cvId: string) => `cv-ia:improve-later:${cvId}`;

/**
 * Les modifications du CV global pas encore enregistrées, gardées sur ce
 * téléphone (réseau coupé, application fermée). Effacées à l'enregistrement,
 * à l'abandon et à la suppression du CV.
 */
export const cvsLocalStorage = {
  readUnsaved: (cvId: string): UnsavedCv | null => {
    try {
      const raw = localStorage.getItem(unsavedKey(cvId));
      return raw ? (JSON.parse(raw) as UnsavedCv) : null;
    } catch {
      return null;
    }
  },
  writeUnsaved: (cvId: string, unsaved: UnsavedCv): void => {
    try {
      localStorage.setItem(unsavedKey(cvId), JSON.stringify(unsaved));
    } catch {
      // Stockage plein ou indisponible : la saisie continue sans copie locale.
    }
  },
  clearUnsaved: (cvId: string): void => {
    try {
      localStorage.removeItem(unsavedKey(cvId));
    } catch {
      // Rien à effacer.
    }
  },
  /** UC-047 : « Plus tard » sur la proposition d'amélioration du CV. */
  isImproveLater: (cvId: string): boolean => {
    try {
      return localStorage.getItem(improveLaterKey(cvId)) === "1";
    } catch {
      return false;
    }
  },
  setImproveLater: (cvId: string): void => {
    try {
      localStorage.setItem(improveLaterKey(cvId), "1");
    } catch {
      // Stockage indisponible : la proposition reviendra.
    }
  },
};
