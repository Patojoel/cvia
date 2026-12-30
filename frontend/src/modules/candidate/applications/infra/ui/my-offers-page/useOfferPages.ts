import { useSearchParams } from "react-router-dom";

import { paginate } from "@/shared/utils/pagination";

import {
  OFFERS_PER_PAGE,
  readPaging,
  writePaging,
  type MyOffer,
} from "../../../models/MyOffer";

/** UC-113 : une page du tableau, gardée dans l'adresse avec les filtres. */
export function useOfferPages(offers: readonly MyOffer[]) {
  const [params, setParams] = useSearchParams();
  const { page, size } = readPaging(params);
  const { items, ...slice } = paginate(offers, page, size);

  return {
    offers: items,
    slice,
    size,
    sizes: OFFERS_PER_PAGE,
    goTo: (next: number) =>
      setParams((now) => writePaging(now, { page: next, size }), {
        replace: true,
      }),
    resize: (next: number) =>
      setParams((now) => writePaging(now, { page: 1, size: next }), {
        replace: true,
      }),
  };
}
