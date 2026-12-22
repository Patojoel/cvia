import type { AppShellConfig, AppShellLink, AppShellSubLink } from "./types";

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
 * onglet devient « Menu » (il ouvre la barre latérale en tiroir).
 */
export const getMobileTabs = (config: AppShellConfig) => {
  const links = config.navigation.flatMap(({ links }) => links);
  const hasMore = links.some((link) => !link.tab);
  const tabs = links
    .filter((link) => link.tab)
    .slice(0, hasMore ? MAX_TABS - 1 : MAX_TABS);

  return { tabs, hasMore };
};
