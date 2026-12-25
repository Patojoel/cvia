import { skipToken } from "@reduxjs/toolkit/query";

import { splitPacks } from "../../../models/AdminCreditPack";
import { useGetCountryPacksQuery } from "../../api/billingApi";
import { useAdminCountry } from "../useAdminCountry";

/** UC-077 à UC-079 : les packs d'un pays, en vente puis retirés. */
export function usePacksPage() {
  const admin = useAdminCountry();
  const query = useGetCountryPacksQuery(admin.country?.code ?? skipToken, {
    refetchOnMountOrArgChange: true,
  });
  const data = query.isError ? undefined : query.currentData;
  const split = splitPacks(data?.packs ?? []);

  return {
    admin,
    currency: data?.currency,
    featuredPackId: data?.featuredPackId ?? null,
    onSale: split.onSale,
    withdrawn: split.withdrawn,
    isLoading: admin.isInitialLoading || query.isLoading,
    isRefetching: query.isFetching && data !== undefined,
    isError: admin.isError || query.isError,
    error: admin.error ?? query.error,
    isEmpty: data?.packs.length === 0,
    retry: () => {
      admin.retry();
      if (admin.country) void query.refetch();
    },
  };
}

export type PacksPageBehavior = ReturnType<typeof usePacksPage>;
