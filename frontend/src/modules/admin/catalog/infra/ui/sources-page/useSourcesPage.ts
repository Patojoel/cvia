import { useParams, useSearchParams } from "react-router-dom";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";

import {
  readStepFilter,
  SOURCE_STEPS,
  totalSources,
  type SourceStep,
} from "../../../models/JobCatalog";
import { useListJobSourcesInfiniteQuery } from "../../api/catalogApi";

/** UC-119 R5 et UC-122 R2 : les sites d'un pays, par étape, page après page. */
export function useSourcesPage() {
  const { countryCode = "" } = useParams();
  const [params, setParams] = useSearchParams();
  const countryName = useCountryName();
  const step = readStepFilter(params.get("step"));
  const query = useListJobSourcesInfiniteQuery(
    { countryCode, step },
    { refetchOnMountOrArgChange: true },
  );
  // D'une étape à l'autre, les nombres restent : seule la liste change.
  const counts = query.isError ? undefined : query.data?.pages[0]?.counts;
  const pages = query.isError ? undefined : query.currentData?.pages;
  const sources = pages?.flatMap((page) => page.sources);

  return {
    countryCode,
    // Un code inventé dans l'adresse ne doit pas faire planter l'écran.
    countryName: /^[A-Z]{2}$/.test(countryCode) ? countryName(countryCode) : "",
    step,
    filters: counts && [
      { value: "all" as const, count: totalSources(counts) },
      ...SOURCE_STEPS.map((value) => ({ value, count: counts[value] })),
    ],
    filter: (value: SourceStep | "all") =>
      setParams(value === "all" ? {} : { step: value }, { replace: true }),
    sources: sources ?? [],
    isInitialLoading: query.isLoading || (!pages && query.isFetching),
    isRefetching: query.isFetching && !query.isFetchingNextPage && !!pages,
    isError: query.isError,
    error: query.error,
    isEmpty: sources?.length === 0,
    hasMore: !query.isError && query.hasNextPage,
    isLoadingMore: query.isFetchingNextPage,
    loadMore: () => void query.fetchNextPage(),
    retry: () => void query.refetch(),
  };
}

export type SourcesPageBehavior = ReturnType<typeof useSourcesPage>;
