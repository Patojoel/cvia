import { TAILOR_COST } from "@/modules/candidate/cvs/models/TailoredCv";
import { FALLBACK_PRICE } from "@/modules/candidate/job-searches/models/SearchChoices";

import {
  isTopUpOpen,
  packSizeOf,
  packUsesOf,
  priceInMajorUnits,
  pricePerCredit,
  type CreditPack,
} from "../../../../models/CreditPack";
import { useGetMyCreditPacksQuery } from "../../../api/creditsApi";

const NO_PACK: CreditPack[] = [];
const COSTS = { tailoredCv: TAILOR_COST, jobSearch: FALLBACK_PRICE.credits };

/**
 * UC-022 : les packs du pays du compte, avec leur prix dans l'unité de la
 * devise et ce qu'ils permettent de faire. Une erreur n'affiche jamais une
 * ancienne liste.
 */
export function useCreditPacks() {
  const query = useGetMyCreditPacksQuery();
  const data = query.isError ? undefined : query.data;
  const currency = data?.currency ?? null;
  const packs = data?.packs ?? NO_PACK;

  return {
    offers: currency
      ? packs.map((pack) => ({
          pack,
          currency,
          price: priceInMajorUnits(pack.priceMinor, currency),
          perCredit: pricePerCredit(pack, currency),
          uses: packUsesOf(pack.credits, COSTS),
          size: packSizeOf(pack, packs),
        }))
      : [],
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
export type PackOffer = CreditPacksBehavior["offers"][number];
