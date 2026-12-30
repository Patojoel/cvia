import { paperMonth } from "@/modules/candidate/documents/models/CvPaper";
import type { CvLanguage } from "@/modules/candidate/documents/models/CvLayout";
import { safeLink } from "@/modules/candidate/portfolio/models/links";

import type { SitePalette, SiteTemplate } from "./siteStyle";

/**
 * UC-109 et UC-110 : ce que le site d'un candidat montre. Une rubrique cachée
 * arrive vide : le site ne montre alors ni la rubrique ni son lien de menu.
 */

export interface PortfolioSiteImage {
  id: string;
  url: string;
  /** En pixels : la place est réservée avant que l'image arrive. */
  width: number;
  height: number;
}

export interface PortfolioSiteProject {
  id: string;
  title: string;
  role: string;
  year: string;
  place: string;
  description: string;
  links: string[];
  images: PortfolioSiteImage[];
}

export interface PortfolioSiteExperience {
  title: string;
  company: string;
  city: string;
  start: string;
  end: string;
}

export interface PortfolioSiteEducation {
  degree: string;
  school: string;
  city: string;
  year: string;
}

export interface PortfolioSiteLink {
  url: string;
  site: string;
}

export interface PortfolioSite {
  /** La langue du CV : celle des textes du site. */
  language: CvLanguage;
  photoUrl: string | null;
  isListed: boolean;
  template: SiteTemplate;
  palette: SitePalette;
  identity: {
    fullName: string;
    headline: string;
    city: string;
    phone: string;
    email: string;
  };
  headline: string;
  intro: string;
  skills: string[];
  experiences: PortfolioSiteExperience[];
  educations: PortfolioSiteEducation[];
  links: PortfolioSiteLink[];
  projects: PortfolioSiteProject[];
}

const hasText = (value: string) => value.trim().length > 0;

/** Les accents, ligatures et apostrophes d'un titre, pour une adresse lisible. */
const toSlug = (title: string) =>
  title
    .toLowerCase()
    .replace(/œ/g, "oe")
    .replace(/æ/g, "ae")
    .normalize("NFD")
    .replace(/[\u0300-\u036f'’]/g, "")
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+/, "")
    .slice(0, 60)
    .replace(/-+$/, "");

/**
 * Une adresse par projet, dans l'ordre du site. Sans titre utilisable, elle
 * vient de l'identifiant : changer l'ordre des projets ne la change pas.
 */
export const projectSlugs = (
  projects: readonly PortfolioSiteProject[],
): string[] => {
  const used = new Set<string>();
  return projects.map((project) => {
    const base = toSlug(project.title) || `projet-${project.id.slice(-8)}`;
    let slug = base;
    for (let number = 2; used.has(slug); number++) slug = `${base}-${number}`;
    used.add(slug);
    return slug;
  });
};

const indexOfProject = (
  projects: readonly PortfolioSiteProject[],
  id: string,
) => projects.findIndex((project) => project.id === id);

export const projectSlug = (
  projects: readonly PortfolioSiteProject[],
  id: string,
): string => projectSlugs(projects)[indexOfProject(projects, id)] ?? "";

export const findProject = (
  projects: readonly PortfolioSiteProject[],
  slug: string,
): PortfolioSiteProject | null =>
  projects[projectSlugs(projects).indexOf(slug)] ?? null;

/** Le premier suit le dernier ; `null` quand il n'y a qu'un projet. */
export const nextProject = (
  projects: readonly PortfolioSiteProject[],
  id: string,
): PortfolioSiteProject | null => {
  const index = indexOfProject(projects, id);
  if (index < 0 || projects.length < 2) return null;
  return projects[(index + 1) % projects.length] ?? null;
};

/** `null` sans indicatif (`+` ou `00`) : deviner le pays enverrait le message à un inconnu. */
export const whatsappLink = (phone: string): string | null => {
  const international = /^\s*(\+|00)(.*)$/.exec(phone);
  const digits = international?.[2]?.replace(/\D/g, "") ?? "";
  return digits.length >= 8 && digits.length <= 15
    ? `https://wa.me/${digits}`
    : null;
};

const MAX_LABEL = 32;

/** Le nom du site d'un lien, court ; `null` : ce lien ne doit pas être cliquable. */
export const linkLabel = (url: string): string | null => {
  const site = safeLink(url)?.site;
  if (!site) return null;
  return site.length > MAX_LABEL ? `${site.slice(0, MAX_LABEL - 1)}…` : site;
};

export const presentSections = (site: PortfolioSite) => ({
  work: site.projects.length > 0,
  about: hasText(site.intro),
  path: site.experiences.length > 0 || site.educations.length > 0,
  skills: site.skills.length > 0,
  links: site.links.some((link) => safeLink(link.url) !== null),
});

export type SiteSections = ReturnType<typeof presentSections>;

/** UC-109 R5 : la phrase d'accueil, sinon le métier du CV. */
export const welcomeSentence = (site: PortfolioSite): string =>
  site.headline.trim() || site.identity.headline.trim();

export interface PeriodWords {
  since: (from: string) => string;
  range: (from: string, to: string) => string;
}

/** La période d'un poste ; une fin vide est le poste actuel. */
export const sitePeriod = (
  start: string,
  end: string,
  words: PeriodWords,
): string => {
  if (!hasText(start)) return paperMonth(end.trim());
  return hasText(end)
    ? words.range(paperMonth(start), paperMonth(end))
    : words.since(paperMonth(start));
};
