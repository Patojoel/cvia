import type { LocalMessage } from "@/lib/i18n/lang/fr";

/** Un maillon du fil d'Ariane ; sans `href`, c'est la page courante. */
export interface AppCrumb {
  titleId: LocalMessage;
  /** Peut reprendre un paramètre de la route : `/app/offers/:offerId`. */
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

const fillParams = (
  crumb: AppCrumb,
  params: Readonly<Record<string, string | undefined>>,
): AppCrumb =>
  crumb.href?.includes(":")
    ? {
        ...crumb,
        href: crumb.href.replace(/:(\w+)/g, (_, name: string) =>
          encodeURIComponent(params[name] ?? ""),
        ),
      }
    : crumb;

/**
 * Fil de la route la plus profonde qui en déclare un. Un fil d'un seul maillon
 * n'apprend rien (la page a déjà son titre) : il n'est pas affiché.
 */
export function breadcrumbTrail(
  matches: readonly {
    handle?: unknown;
    params?: Readonly<Record<string, string | undefined>>;
  }[],
): AppCrumb[] {
  for (let i = matches.length - 1; i >= 0; i--) {
    const handle = matches[i]?.handle;
    if (hasCrumbs(handle)) {
      const params = matches[i]?.params ?? {};
      return handle.crumbs.length > 1
        ? handle.crumbs.map((crumb) => fillParams(crumb, params))
        : [];
    }
  }
  return [];
}
