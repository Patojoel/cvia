import type { AppCrumb } from "./breadcrumbs";
import type {
  AppShellConfig,
  AppShellGroup,
  AppShellLink,
  AppShellSubLink,
} from "./types";

/** Toutes les entrées de la navigation (liens et sous-liens), à plat. */
const allEntries = (
  config: AppShellConfig,
): (AppShellLink | AppShellSubLink)[] =>
  config.navigation.flatMap(({ links }) =>
    links.flatMap((link) => [link, ...(link.items ?? [])]),
  );

/**
 * Vrai si `pathname` est `href` ou l'une de ses sous-pages (`/app/cvs/123`
 * active « Mes CV »). La page d'accueil n'est active que pour elle-même.
 */
export const isPathActive = (
  href: string,
  pathname: string,
  homeHref: string,
): boolean =>
  href === homeHref
    ? pathname === href || pathname === `${href}/`
    : pathname === href || pathname.startsWith(`${href}/`);

/** Entrée la plus précise qui correspond à la page affichée (préfixe le plus long). */
export const findActiveEntry = (config: AppShellConfig, pathname: string) =>
  allEntries(config)
    .filter(({ href }) => isPathActive(href, pathname, config.homeHref))
    .sort((a, b) => b.href.length - a.href.length)[0];

const MAX_TABS = 5;

/**
 * Onglets du bas sur mobile. S'il reste des liens hors onglets, le dernier
 * onglet devient « Menu » (il ouvre la barre latérale en tiroir), sauf si
 * l'espace s'en passe (`mobileMenu: false`).
 */
export const getMobileTabs = (config: AppShellConfig) => {
  const links = config.navigation.flatMap(({ links }) => links);
  const hasMore =
    config.mobileMenu !== false && links.some((link) => !link.tab);
  const tabs = links
    .filter((link) => link.tab)
    .slice(0, hasMore ? MAX_TABS - 1 : MAX_TABS);

  return { tabs, hasMore };
};

/**
 * Barre latérale : l'action principale de l'espace passe en bouton au-dessus
 * des liens, elle ne se répète donc pas dans les groupes.
 */
export const splitFeatured = (
  config: AppShellConfig,
): { featured?: AppShellLink; groups: AppShellGroup[] } => ({
  featured: config.navigation
    .flatMap(({ links }) => links)
    .find((link) => link.featured),
  groups: config.navigation
    .map((group) => ({
      ...group,
      links: group.links.filter((link) => !link.featured),
    }))
    .filter(({ links }) => links.length > 0),
});

export interface HeaderBack {
  href: string;
  /** Faux sur un onglet : sur téléphone, les onglets du bas suffisent. */
  onMobile: boolean;
}

/**
 * Où mène « Retour » : au parent du fil d'Ariane ; sans fil, à l'accueil de
 * l'espace. Seuls l'accueil et les pages d'entrée n'en ont pas. La destination
 * ne dépend pas de l'historique du navigateur.
 */
export const headerBack = (
  config: AppShellConfig,
  pathname: string,
  trail: readonly AppCrumb[],
): HeaderBack | undefined => {
  if (config.entryHrefs?.includes(pathname)) return undefined;
  const parent = trail.slice(0, -1).findLast(({ href }) => href);
  if (parent?.href) return { href: parent.href, onMobile: true };
  if (isPathActive(config.homeHref, pathname, config.homeHref))
    return undefined;

  const link = config.navigation
    .flatMap(({ links }) => links)
    .find(({ href }) => href === pathname);
  return {
    href: config.homeHref,
    onMobile: !link?.tab || link.featured === true,
  };
};
