import type { LocalMessage } from "@/lib/i18n/lang/fr";

/** Un maillon du fil d'Ariane ; sans `href`, c'est la page courante. */
export interface AppCrumb {
  titleId: LocalMessage;
  href?: string;
}

/** `handle` d'une route qui affiche un fil d'Ariane. */
export interface CrumbsHandle {
  crumbs: AppCrumb[];
}

/** À poser dans `handle` d'une route : `handle: crumbs(parent, page)`. */
export const crumbs = (...trail: AppCrumb[]): CrumbsHandle => ({
  crumbs: trail,
});

const hasCrumbs = (handle: unknown): handle is CrumbsHandle =>
  typeof handle === "object" &&
  handle !== null &&
  Array.isArray((handle as Partial<CrumbsHandle>).crumbs);

/**
 * Fil de la route la plus profonde qui en déclare un. Un fil d'un seul maillon
 * n'apprend rien (la page a déjà son titre) : il n'est pas affiché.
 */
export function breadcrumbTrail(
  matches: readonly { handle?: unknown }[],
): AppCrumb[] {
  for (let i = matches.length - 1; i >= 0; i--) {
    const handle = matches[i]?.handle;
    if (hasCrumbs(handle)) {
      return handle.crumbs.length > 1 ? handle.crumbs : [];
    }
  }
  return [];
}

/**
 * Sur mobile, on ne garde que le premier maillon, le parent direct et la page :
 * les maillons entre les deux se replient derrière « … ».
 */
export const isFoldedOnMobile = (index: number, length: number) =>
  index > 0 && index < length - 2;
