import { useLocation, useSearchParams } from "react-router-dom";

import {
  PAGE_SIZES,
  pageInfo,
  paginate,
  readPaging,
  writePaging,
  type PageInfo,
} from "@/shared/utils/pagination";

interface PagingOptions {
  /** À donner quand l'écran a plusieurs listes : chacune garde sa page. */
  name?: string;
  sizes?: readonly number[];
}

/** Ce qu'il faut à `Paged` et à `ListGroup` pour montrer les pages. */
export interface PaginationBehavior {
  slice: PageInfo;
  size: number;
  sizes: readonly number[];
  onPage: (page: number) => void;
  onSize: (size: number) => void;
}

/** La page demandée et le nombre de lignes, gardés dans l'adresse : pour une liste que l'API découpe. */
export function usePaging({
  name = "",
  sizes = PAGE_SIZES,
}: PagingOptions = {}) {
  const [params, setParams] = useSearchParams();
  const { state } = useLocation();
  const { page, size } = readPaging(params, name, sizes);
  const go = (next: { page: number; size: number }) =>
    setParams((now) => writePaging(now, next, name, sizes), {
      replace: true,
      state,
    });

  return {
    page,
    size,
    /** `read` : la page lue et le total, tels que l'API les a rendus. */
    paginationOf: (read: {
      page: number;
      total: number;
    }): PaginationBehavior => ({
      slice: pageInfo(read.page, size, read.total),
      size,
      sizes,
      onPage: (next) => go({ page: next, size }),
      onSize: (next) => go({ page: 1, size: next }),
    }),
  };
}

/** Une page d'une liste déjà chargée en entier. */
export function useListPages<T>(items: readonly T[], options?: PagingOptions) {
  const { page, size, paginationOf } = usePaging(options);
  const shown = paginate(items, page, size);
  return {
    items: shown.items,
    pagination: paginationOf({ page: shown.page, total: shown.total }),
  };
}
