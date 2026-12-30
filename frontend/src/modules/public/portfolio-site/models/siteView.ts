import { safeLink } from "@/modules/candidate/portfolio/models/links";

import {
  linkLabel,
  presentSections,
  projectSlugs,
  welcomeSentence,
  whatsappLink,
  type PortfolioSite,
  type PortfolioSiteProject,
} from "./PortfolioSite";
import { yearsOfWork } from "./yearsOfWork";

export interface SiteExternalLink {
  href: string;
  label: string;
}

export interface SiteViewProject extends PortfolioSiteProject {
  slug: string;
  /** Le rôle, le lieu et l'année, sans ce qui manque. */
  facts: string[];
  /** Les liens sûrs seulement. */
  externalLinks: SiteExternalLink[];
}

const externalLink = (url: string, label?: string): SiteExternalLink[] => {
  const safe = safeLink(url);
  const text = label?.trim() || linkLabel(url);
  return safe && text ? [{ href: safe.href, label: text }] : [];
};

/** Le numéro à appeler, sans ses espaces. */
const phoneLink = (phone: string) => {
  const digits = phone.replace(/[^\d+]/g, "");
  return digits ? `tel:${digits}` : null;
};

const filled = (...values: string[]) =>
  values.map((value) => value.trim()).filter(Boolean);

/**
 * Tout ce que les six modèles lisent, calculé une fois. Aucune photo de projet
 * n'y sert d'image d'accueil (UC-118 R3) : l'accueil montre le candidat.
 */
export const siteView = (site: PortfolioSite, today: Date) => {
  const slugs = projectSlugs(site.projects);
  const { headline: job, city } = site.identity;
  const welcome = welcomeSentence(site);
  return {
    site,
    sections: presentSections(site),
    welcome,
    /** Le métier et la ville, sans le métier quand la phrase d'accueil le dit déjà. */
    jobAndCity: filled(welcome === job.trim() ? "" : job, city),
    years: yearsOfWork(site.experiences, today),
    projects: site.projects.map((project, index): SiteViewProject => ({
      ...project,
      slug: slugs[index]!,
      facts: filled(project.role, project.place, project.year),
      externalLinks: project.links.flatMap((link) => externalLink(link)),
    })),
    whatsapp: whatsappLink(site.identity.phone),
    phone: phoneLink(site.identity.phone),
    links: site.links.flatMap((link) => externalLink(link.url, link.site)),
  };
};

export type SiteView = ReturnType<typeof siteView>;
