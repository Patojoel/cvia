import type { PortfolioTemplate } from "./Portfolio";

export type ProjectBlock = "heading" | "images" | "description" | "links";

/** L'ordre et l'allure d'un modèle : un seul composant les lit. */
export interface TemplateLayout {
  order: readonly ProjectBlock[];
  /** `full` : une image par ligne, en grand ; `grid` : vignettes sur deux colonnes. */
  images: "full" | "grid";
  imageRatio: "wide" | "square" | "tall";
  skillsFirst: boolean;
  /** La présentation en grand, pour les métiers des mots. */
  largeIntro: boolean;
  centeredHeader: boolean;
}

const base: TemplateLayout = {
  order: ["heading", "description", "images", "links"],
  images: "grid",
  imageRatio: "wide",
  skillsFirst: false,
  largeIntro: false,
  centeredHeader: false,
};

const LAYOUTS: Record<PortfolioTemplate, TemplateLayout> = {
  general: base,
  developer: {
    ...base,
    order: ["heading", "links", "description", "images"],
    skillsFirst: true,
  },
  designer: {
    ...base,
    order: ["images", "heading", "description", "links"],
    imageRatio: "square",
    centeredHeader: true,
  },
  communication: {
    ...base,
    order: ["heading", "description", "links", "images"],
    largeIntro: true,
  },
  architecture: {
    ...base,
    order: ["heading", "images", "description", "links"],
    images: "full",
  },
  photo_video: {
    ...base,
    order: ["images", "heading", "links", "description"],
    images: "full",
    imageRatio: "tall",
    centeredHeader: true,
  },
};

export const templateLayout = (template: PortfolioTemplate): TemplateLayout =>
  LAYOUTS[template];
