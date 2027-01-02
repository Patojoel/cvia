import { useState } from "react";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useListPages } from "@/shared/hooks/usePaging";

import type { PreparedCountry } from "../../../models/JobCatalog";
import { useGetCatalogOverviewQuery } from "../../api/catalogApi";

/** UC-119 et UC-122 R2 : les pays préparés et le budget gratuit de recherche. */
export function useCatalogPage() {
  const countryName = useCountryName();
  const [isImporting, setImporting] = useState(false);
  const query = useGetCatalogOverviewQuery(undefined, {
    refetchOnMountOrArgChange: true,
  });
  const data = query.isError ? undefined : query.data;
  const sum = (count: (country: PreparedCountry) => number) =>
    (data?.countries ?? []).reduce((total, one) => total + count(one), 0);

  const countries = useListPages(data?.countries ?? [], { name: "countries" });

  return {
    countryPages: countries.pagination,
    countries: countries.items.map((country) => ({
      ...country,
      name: countryName(country.countryCode),
    })),
    todo: data?.todo ?? [],
    openPostings: sum((country) => country.openPostings),
    newPostings: sum((country) => country.newPostings),
    apify: data?.apify ?? null,
    isInitialLoading: query.isLoading,
    isRefetching: query.isFetching && data !== undefined,
    isError: query.isError,
    error: query.error,
    retry: () => void query.refetch(),
    isImporting,
    openImport: () => setImporting(true),
    closeImport: () => setImporting(false),
  };
}

export type CatalogPageBehavior = ReturnType<typeof useCatalogPage>;
