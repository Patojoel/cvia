import {
  isTopUpOpen,
  priceInMajorUnits,
  type CreditPack,
} from "../../../../models/CreditPack";
import { useGetMyCreditPacksQuery } from "../../../api/creditsApi";

const NO_PACK: CreditPack[] = [];

/**
 * UC-022 : les packs du pays du compte, avec leur prix dans l'unité de la
 * devise. Une erreur n'affiche jamais une ancienne liste.
 */
export function useCreditPacks() {
  const query = useGetMyCreditPacksQuery();
  const data = query.isError ? undefined : query.data;
  const currency = data?.currency ?? null;
  const featured = data?.packs.find((pack) => pack.isFeatured);

  return {
    packs: data?.packs ?? NO_PACK,
    /** R3 : le nom du pack « le plus choisi », s'il est connu. */
    featuredCode: featured && featured.code !== "other" ? featured.code : null,
    currency,
    priceOf: (pack: CreditPack) =>
      currency ? priceInMajorUnits(pack.priceMinor, currency) : 0,
    isInitialLoading: query.isLoading,
    isRefetching: query.isFetching && data !== undefined,
    isError: query.isError,
    error: query.error,
    isRetrying: query.isFetching,
    /** R6 : la recharge n'est pas encore ouverte dans le pays du compte. */
    isClosed: data !== undefined && !isTopUpOpen(data),
    retry: () => void query.refetch(),
  };
}

export type CreditPacksBehavior = ReturnType<typeof useCreditPacks>;
