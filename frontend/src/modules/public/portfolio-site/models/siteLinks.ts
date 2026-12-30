/** UC-108 et UC-110 : les adresses d'un site et les liens qu'il montre. */

const SITE_NAMES: Record<string, string> = {
  linkedin: "LinkedIn",
  github: "GitHub",
  gitlab: "GitLab",
  behance: "Behance",
  dribbble: "Dribbble",
  youtube: "YouTube",
  instagram: "Instagram",
  facebook: "Facebook",
  x: "X",
  tiktok: "TikTok",
};

/** Le nom d'un site connu ; vide : le site montre alors le nom de domaine. */
export const linkSiteName = (code: string): string =>
  Object.hasOwn(SITE_NAMES, code) ? SITE_NAMES[code]! : "";

export const portfolioSitePath = (address: string): string =>
  `/portfolio/${encodeURIComponent(address)}`;

export const portfolioProjectPath = (address: string, slug: string): string =>
  `${portfolioSitePath(address)}/${encodeURIComponent(slug)}`;

/** Le site lui-même : son nom de domaine (avec le port) et son adresse. */
export interface SiteOrigin {
  host: string;
  address: string;
}

const withoutWww = (host: string) => host.toLowerCase().replace(/^www\./, "");

/** Ce lien mène-t-il à ce même site (accueil ou page d'un projet) ? */
export const isOwnSiteLink = (
  url: string,
  { host, address }: SiteOrigin,
): boolean => {
  if (!address || !URL.canParse(url)) return false;
  const link = new URL(url);
  const own = portfolioSitePath(address).toLowerCase();
  const path = link.pathname.toLowerCase();
  return (
    withoutWww(link.host) === withoutWww(host) &&
    (path === own || path.startsWith(`${own}/`))
  );
};

/** Le titre de l'onglet : « Nom, métier », ou « Projet, nom » sur la page d'un projet. */
export const siteTitle = (...parts: string[]): string =>
  parts
    .map((part) => part.trim())
    .filter(Boolean)
    .join(", ");
