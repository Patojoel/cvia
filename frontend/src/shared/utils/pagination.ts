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

/** Une page demandée qui n'existe pas (adresse modifiée, ligne retirée) devient la plus proche. */
export function paginate<T>(
  items: readonly T[],
  wanted: number,
  size: number,
): PageSlice<T> {
  const pageCount = Math.max(1, Math.ceil(items.length / size));
  const page = Number.isInteger(wanted)
    ? Math.min(Math.max(wanted, 1), pageCount)
    : 1;
  const start = (page - 1) * size;
  const shown = items.slice(start, start + size);
  return {
    items: shown,
    page,
    pageCount,
    from: shown.length > 0 ? start + 1 : 0,
    to: start + shown.length,
    total: items.length,
  };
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
