import type {
  SitePalette,
  SiteTemplate,
} from "@/modules/public/portfolio-site/models/siteStyle";
import { TEMPLATE_STYLES } from "@/modules/public/portfolio-site/models/siteStyle";

import { normalizeLink, safeLink } from "./links";

/** UC-109 R3 : les rubriques qui se cachent. */
export const SITE_SECTIONS = ["about", "path", "skills", "links"] as const;
export type SiteSection = (typeof SITE_SECTIONS)[number];

/** Les bornes du serveur (`PortfolioRules`). */
export const PORTFOLIO_LIMITS = {
  projects: 12,
  images: 5,
  links: 3,
  headline: 100,
  intro: 600,
  title: 100,
  role: 100,
  description: 1200,
  link: 300,
  year: 20,
  place: 80,
} as const;

export interface PortfolioImage {
  id: string;
  url: string;
  /** En pixels : la place est réservée avant que l'image arrive. */
  width: number;
  height: number;
}

export interface PortfolioProject {
  id: string;
  title: string;
  role: string;
  year: string;
  /** Lieu ou client. */
  place: string;
  description: string;
  links: string[];
  images: PortfolioImage[];
}

/** UC-118 : l'allure du site ; l'écriture appartient au modèle. */
export interface SiteLook {
  template: SiteTemplate;
  palette: SitePalette;
  hiddenSections: SiteSection[];
}

/** UC-110 : les réglages de mise en ligne ; l'adresse reste réservée hors ligne. */
export interface SiteSettings {
  address: string;
  isOnline: boolean;
  showsPhone: boolean;
  isListed: boolean;
}

export interface Portfolio extends SiteLook {
  headline: string;
  intro: string;
  projects: PortfolioProject[];
  /** `null` : jamais mis en ligne. */
  site: SiteSettings | null;
  suggestedAddress: string;
  /** L'apparence a déjà été enregistrée ; sinon, ce sont les valeurs de départ. */
  isSaved: boolean;
}

/** Un projet en cours de saisie. */
export interface ProjectDraft {
  title: string;
  role: string;
  year: string;
  place: string;
  description: string;
  links: string[];
}

export const emptyDraft = (): ProjectDraft => ({
  title: "",
  role: "",
  year: "",
  place: "",
  description: "",
  links: [],
});

export const draftOf = (project: PortfolioProject | null): ProjectDraft =>
  project
    ? {
        title: project.title,
        role: project.role,
        year: project.year,
        place: project.place,
        description: project.description,
        links: [...project.links],
      }
    : emptyDraft();

/** Ce qui sera enregistré : sans espaces autour, sans lien vide, liens écrits comme le serveur. */
export const cleanDraft = (draft: ProjectDraft): ProjectDraft => ({
  title: draft.title.trim(),
  role: draft.role.trim(),
  year: draft.year.trim(),
  place: draft.place.trim(),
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

/** UC-118 R2 : changer de modèle remet sa couleur de départ. */
export const withTemplate = <T extends Pick<SiteLook, "template" | "palette">>(
  look: T,
  template: SiteTemplate,
): T =>
  template === look.template
    ? look
    : { ...look, template, palette: TEMPLATE_STYLES[template].palette };

export const toggleSection = <T extends Pick<SiteLook, "hiddenSections">>(
  look: T,
  section: SiteSection,
): T => ({
  ...look,
  hiddenSections: SITE_SECTIONS.filter(
    (item) => look.hiddenSections.includes(item) !== (item === section),
  ),
});

/** UC-110 R4 : mettre en ligne demande un CV global et un projet. */
export const publishBlocker = (
  hasCv: boolean,
  projectCount: number,
): "cv" | "project" | null =>
  !hasCv ? "cv" : projectCount === 0 ? "project" : null;
