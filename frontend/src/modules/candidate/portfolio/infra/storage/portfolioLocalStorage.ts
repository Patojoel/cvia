import { generateUuid } from "@/shared/utils/generateUuid";

import type { ProjectDraft } from "../../models/Portfolio";

/** Un projet pas encore enregistré, avec la demande de description en cours. */
export interface ProjectForm {
  draft: ProjectDraft;
  notes: string;
  descriptionId: string | null;
}

const projectKey = (userId: string, projectId: string) =>
  `cv-ia:unsaved-project:${userId}:${projectId}`;
const introKey = (userId: string) => `cv-ia:unsaved-portfolio-intro:${userId}`;
const newProjectKey = (userId: string) => `cv-ia:new-project:${userId}`;

const read = (key: string): string | null => {
  try {
    return localStorage.getItem(key);
  } catch {
    return null;
  }
};
/** `null` efface. Stockage indisponible : la saisie continue sans copie locale. */
const write = (key: string, value: string | null): void => {
  try {
    if (value === null) localStorage.removeItem(key);
    else localStorage.setItem(key, value);
  } catch {
    // Rien à faire.
  }
};

/** Les brouillons du portfolio, gardés sur ce téléphone (comme ceux du CV). */
export const portfolioLocalStorage = {
  readProject: (userId: string, projectId: string): ProjectForm | null => {
    try {
      const raw = read(projectKey(userId, projectId));
      return raw ? (JSON.parse(raw) as ProjectForm) : null;
    } catch {
      return null;
    }
  },
  writeProject: (
    userId: string,
    projectId: string,
    form: ProjectForm | null,
  ): void => write(projectKey(userId, projectId), form && JSON.stringify(form)),
  readIntro: (userId: string): string | null => read(introKey(userId)),
  writeIntro: (userId: string, intro: string | null): void =>
    write(introKey(userId), intro),
  /** L'id du projet en cours de création : « Ajouter » y revient tant qu'il n'est pas enregistré. */
  newProjectId: (userId: string): string => {
    const id = read(newProjectKey(userId)) ?? generateUuid();
    write(newProjectKey(userId), id);
    return id;
  },
  forgetNewProject: (userId: string, projectId: string): void => {
    if (read(newProjectKey(userId)) === projectId)
      write(newProjectKey(userId), null);
  },
};
