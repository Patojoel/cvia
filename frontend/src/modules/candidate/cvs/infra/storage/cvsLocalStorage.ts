import type { UnsavedCv } from "../../models/cvEditing";

const unsavedKey = (cvId: string) => `cv-ia:unsaved-cv:${cvId}`;
const identityKey = (userId: string) => `cv-ia:identity-known:${userId}`;

/**
 * Les modifications du CV global pas encore enregistrées, gardées sur ce
 * téléphone (réseau coupé, application fermée). Effacées à l'enregistrement,
 * à l'abandon et à la suppression du CV.
 */
export const cvsLocalStorage = {
  /** UC-038 R1 : ce compte a déjà donné son identité ; inutile de le revérifier à chaque ouverture. */
  isIdentityKnown: (userId: string): boolean => {
    try {
      return localStorage.getItem(identityKey(userId)) !== null;
    } catch {
      return false;
    }
  },
  rememberIdentity: (userId: string): void => {
    try {
      localStorage.setItem(identityKey(userId), "1");
    } catch {
      // Stockage indisponible : on relira le brouillon à la prochaine ouverture.
    }
  },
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
};
