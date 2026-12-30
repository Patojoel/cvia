import { generateUuid } from "@/shared/utils/generateUuid";

import type { ProjectDraft } from "../../models/Portfolio";

/** Une réalisation pas encore enregistrée, avec la demande de texte en cours. */
export interface ProjectForm {
  draft: ProjectDraft;
  descriptionId: string | null;
}

/** Les réglages d'adresse choisis mais pas encore envoyés. */
export interface SiteDraft {
  address?: string;
  showsPhone?: boolean;
  isListed?: boolean;
}

const projectKey = (userId: string, projectId: string) =>
  `cv-ia:unsaved-project:${userId}:${projectId}`;
const textKey = (userId: string, field: "headline" | "intro") =>
  `cv-ia:unsaved-portfolio-${field}:${userId}`;
const newProjectKey = (userId: string) => `cv-ia:new-project:${userId}`;
const siteKey = (userId: string) => `cv-ia:unsaved-portfolio-site:${userId}`;
const stepKey = (userId: string) => `cv-ia:portfolio-step:${userId}`;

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
  readSite: (userId: string): SiteDraft => {
    try {
      return JSON.parse(read(siteKey(userId)) ?? "{}") as SiteDraft;
    } catch {
      return {};
    }
  },
  writeSite: (userId: string, draft: SiteDraft | null): void =>
    write(siteKey(userId), draft && JSON.stringify(draft)),
  /** UC-116 R2 : l'étape du parcours, pour le reprendre après la croix. */
  readStep: (userId: string): string | null => read(stepKey(userId)),
  writeStep: (userId: string, step: string): void =>
    write(stepKey(userId), step),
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
  readText: (userId: string, field: "headline" | "intro"): string | null =>
    read(textKey(userId, field)),
  writeText: (
    userId: string,
    field: "headline" | "intro",
    value: string | null,
  ): void => write(textKey(userId, field), value),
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
