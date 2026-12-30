import {
  normalizeLink,
  safeLink,
} from "@/modules/candidate/portfolio/models/links";

import type { CvLink } from "./CvDocument";

/**
 * UC-108 : les liens professionnels du CV. Copie des règles du serveur
 * (`CvLinks`, `CvLinkSites`) : le serveur décide, l'écran prévient avant.
 */

export const MAX_CV_LINKS = 8;

const SITE_HOSTS = {
  linkedin: ["linkedin.com"],
  github: ["github.com"],
  gitlab: ["gitlab.com"],
  behance: ["behance.net"],
  dribbble: ["dribbble.com"],
  youtube: ["youtube.com", "youtu.be"],
  instagram: ["instagram.com"],
  facebook: ["facebook.com"],
  x: ["x.com", "twitter.com"],
  tiktok: ["tiktok.com"],
} as const;

type KnownSite = keyof typeof SITE_HOSTS;
export type CvLinkSite = KnownSite | "website";
/** Ce qu'une offre peut demander : un site connu, ou un portfolio. */
export type AskedLink = KnownSite | "portfolio";

const KNOWN_SITES = Object.keys(SITE_HOSTS) as KnownSite[];
const ASKED_LINKS: readonly AskedLink[] = [...KNOWN_SITES, "portfolio"];

export const emptyLink = (): CvLink => ({ url: "", onCv: true });

/** R2 : l'hôte exact ou un sous-domaine ; `null` : pas encore une adresse acceptée. */
export const linkSiteOf = (typed: string): CvLinkSite | null => {
  const host = safeLink(normalizeLink(typed))?.site;
  if (!host) return null;
  return (
    KNOWN_SITES.find((site) =>
      SITE_HOSTS[site].some(
        (known) => host === known || host.endsWith(`.${known}`),
      ),
    ) ?? "website"
  );
};

/** Deux écritures d'une même adresse : « www. », la casse et le « / » final ne comptent pas. */
export const linkKey = (typed: string): string => {
  const safe = safeLink(normalizeLink(typed));
  if (!safe) return typed.trim();
  const { pathname, search, hash } = new URL(safe.href);
  return `${safe.site}${pathname.replace(/\/+$/, "").toLowerCase()}${search}${hash}`;
};

export type LinkProblem = "invalid" | "duplicate";

/** R1 : ce qui empêche d'enregistrer ce lien. Une ligne vide ne gêne pas : elle ne part pas. */
export const linkProblem = (
  links: readonly CvLink[],
  index: number,
): LinkProblem | null => {
  const url = links[index]?.url ?? "";
  if (!url.trim()) return null;
  if (!safeLink(normalizeLink(url))) return "invalid";
  const key = linkKey(url);
  return links.slice(0, index).some((other) => linkKey(other.url) === key)
    ? "duplicate"
    : null;
};

export const hasLinkProblem = (links: readonly CvLink[]): boolean =>
  links.some((_, index) => linkProblem(links, index) !== null);

/** Les liens tels qu'ils partent à l'API : écrits comme le serveur, sans ceux qu'il refuserait. */
export const cleanLinks = (links: readonly CvLink[]): CvLink[] =>
  links
    .flatMap(({ url, onCv }, index) => {
      const safe = safeLink(normalizeLink(url));
      return safe && linkProblem(links, index) === null
        ? [{ url: safe.href, onCv }]
        : [];
    })
    .slice(0, MAX_CV_LINKS);

/** R7 : sans « https:// », « www. » ni « / » final. */
export const shownLink = (url: string): string =>
  url
    .replace(/^https:\/\//i, "")
    .replace(/^www\./i, "")
    .replace(/\/+$/, "");

/** R6 : ce que l'offre demande et que le CV n'a pas ; un site inconnu de cet écran est ignoré. */
export const askedLinksOf = (
  asked: readonly string[] | undefined,
): AskedLink[] => ASKED_LINKS.filter((site) => asked?.includes(site));
