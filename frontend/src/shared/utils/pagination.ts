/** Une page d'une liste déjà chargée, et ce qu'elle montre. */
export interface PageSlice<T> {
  items: T[];
  page: number;
  pageCount: number;
  /** « 11 à 20 sur 23 » ; 0 quand la liste est vide. */
  from: number;
  to: number;
  total: number;
}

/** Ce que montre une page, sans ses lignes : assez pour dessiner les boutons. */
export type PageInfo = Omit<PageSlice<unknown>, "items">;

/** Une page demandée qui n'existe pas (adresse modifiée, ligne retirée) devient la plus proche. */
export function pageInfo(
  wanted: number,
  size: number,
  total: number,
): PageInfo {
  const pageCount = Math.max(1, Math.ceil(total / size));
  const page = Number.isInteger(wanted)
    ? Math.min(Math.max(wanted, 1), pageCount)
    : 1;
  const start = (page - 1) * size;
  return {
    page,
    pageCount,
    from: total > 0 ? start + 1 : 0,
    to: Math.min(start + size, total),
    total,
  };
}

export function paginate<T>(
  items: readonly T[],
  wanted: number,
  size: number,
): PageSlice<T> {
  const info = pageInfo(wanted, size, items.length);
  const start = (info.page - 1) * size;
  return { ...info, items: items.slice(start, start + size) };
}

/** Le nombre de lignes par page, au choix ; le premier sans choix. */
export const PAGE_SIZES: readonly number[] = [10, 20, 50];

/** Pour une petite liste au milieu d'un écran qui dit autre chose. */
export const SHORT_PAGE_SIZES: readonly number[] = [5, 10, 20];

export interface Paging {
  page: number;
  size: number;
}

/** `page` et `size`, ou `paymentsPage` et `paymentsSize` quand l'écran a plusieurs listes. */
const pagingKeys = (name: string) =>
  name
    ? { page: `${name}Page`, size: `${name}Size` }
    : { page: "page", size: "size" };

/** La page vit dans l'adresse : le retour depuis une ligne la retrouve. */
export function readPaging(
  params: URLSearchParams,
  name = "",
  sizes = PAGE_SIZES,
): Paging {
  const keys = pagingKeys(name);
  const page = Number(params.get(keys.page));
  return {
    page: Number.isInteger(page) && page > 0 ? page : 1,
    size:
      sizes.find((size) => String(size) === params.get(keys.size)) ??
      (sizes[0] as number),
  };
}

export function writePaging(
  params: URLSearchParams,
  { page, size }: Paging,
  name = "",
  sizes = PAGE_SIZES,
): URLSearchParams {
  const keys = pagingKeys(name);
  const next = new URLSearchParams(params);
  next.delete(keys.page);
  next.delete(keys.size);
  if (page > 1) next.set(keys.page, String(page));
  if (size !== sizes[0]) next.set(keys.size, String(size));
  return next;
}

const MAX_LINKS = 7;

/** Les numéros à toucher : 7 au plus, `"gap"` pour les pages sautées. */
export function pageLinks(page: number, pageCount: number): (number | "gap")[] {
  const range = (from: number, to: number) =>
    Array.from({ length: to - from + 1 }, (_, index) => from + index);
  if (pageCount <= MAX_LINKS) return range(1, pageCount);
  if (page <= 4) return [...range(1, 5), "gap", pageCount];
  if (page >= pageCount - 3)
    return [1, "gap", ...range(pageCount - 4, pageCount)];
  return [1, "gap", page - 1, page, page + 1, "gap", pageCount];
}
