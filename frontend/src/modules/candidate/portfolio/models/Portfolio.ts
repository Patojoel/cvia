import { normalizeLink, safeLink } from "./links";

/** UC-101 R2 : un modèle par famille de métiers. */
export const PORTFOLIO_TEMPLATES = [
  "developer",
  "designer",
  "communication",
  "architecture",
  "photo_video",
  "general",
] as const;
export type PortfolioTemplate = (typeof PORTFOLIO_TEMPLATES)[number];

/** Un modèle inconnu de ce front s'affiche comme le général. */
export const asTemplate = (value: string): PortfolioTemplate =>
  PORTFOLIO_TEMPLATES.find((template) => template === value) ?? "general";

/** Les bornes du serveur (`PortfolioRules`). */
export const PORTFOLIO_LIMITS = {
  projects: 12,
  images: 5,
  links: 3,
  intro: 600,
  title: 100,
  role: 100,
  description: 1200,
  link: 300,
} as const;

export interface PortfolioImage {
  id: string;
  url: string;
}

export interface PortfolioProject {
  id: string;
  title: string;
  role: string;
  description: string;
  links: string[];
  images: PortfolioImage[];
}

export interface Portfolio {
  template: PortfolioTemplate;
  intro: string;
  projects: PortfolioProject[];
  isSaved: boolean;
}

/** Un projet en cours de saisie. */
export interface ProjectDraft {
  title: string;
  role: string;
  description: string;
  links: string[];
}

export const emptyDraft = (): ProjectDraft => ({
  title: "",
  role: "",
  description: "",
  links: [],
});

export const draftOf = (project: PortfolioProject | null): ProjectDraft =>
  project
    ? {
        title: project.title,
        role: project.role,
        description: project.description,
        links: [...project.links],
      }
    : emptyDraft();

/** Ce qui sera enregistré : sans espaces autour, sans lien vide, liens écrits comme le serveur. */
export const cleanDraft = (draft: ProjectDraft): ProjectDraft => ({
  title: draft.title.trim(),
  role: draft.role.trim(),
  description: draft.description.trim(),
  links: draft.links
    .map(normalizeLink)
    .filter(Boolean)
    .map((link) => safeLink(link)?.href ?? link),
});

export const isSameDraft = (a: ProjectDraft, b: ProjectDraft): boolean =>
  JSON.stringify(cleanDraft(a)) === JSON.stringify(cleanDraft(b));

/** Ce qui empêche d'enregistrer : le titre manquant, les rangs des liens refusés. */
export const draftProblems = (draft: ProjectDraft) => ({
  title: draft.title.trim().length === 0,
  links: draft.links.flatMap((link, index) =>
    link.trim() && !safeLink(normalizeLink(link)) ? [index] : [],
  ),
});

export const canAddProject = (portfolio: Portfolio): boolean =>
  portfolio.projects.length < PORTFOLIO_LIMITS.projects;
