import { useParams, useSearchParams } from "react-router-dom";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { usePaging } from "@/shared/hooks/usePaging";

import {
  readStepFilter,
  SOURCE_STEPS,
  totalSources,
  type SourceStep,
} from "../../../models/JobCatalog";
import { useListJobSourcesQuery } from "../../api/catalogApi";

/** UC-119 R5 et UC-122 R2 : les sites d'un pays, par étape, page par page. */
export function useSourcesPage() {
  const { countryCode = "" } = useParams();
  const [params, setParams] = useSearchParams();
  const countryName = useCountryName();
  const step = readStepFilter(params.get("step"));
  const paging = usePaging();
  const query = useListJobSourcesQuery(
    { countryCode, step, page: paging.page, size: paging.size },
    { refetchOnMountOrArgChange: true },
  );
  // D'une étape à l'autre, les nombres restent : seule la liste change.
  const counts = query.isError ? undefined : query.data?.counts;
  // Une ancienne page sans site ne dit rien de la nouvelle étape.
  const read = query.isError
    ? undefined
    : (query.currentData ?? (query.data?.total ? query.data : undefined));

  return {
    countryCode,
    // Un code inventé dans l'adresse ne doit pas faire planter l'écran.
    countryName: /^[A-Z]{2}$/.test(countryCode) ? countryName(countryCode) : "",
    step,
    filters: counts && [
      { value: "all" as const, count: totalSources(counts) },
      ...SOURCE_STEPS.map((value) => ({ value, count: counts[value] })),
    ],
    // Une autre étape repart de la première page.
    filter: (value: SourceStep | "all") =>
      setParams(value === "all" ? {} : { step: value }, { replace: true }),
    sources: read?.sources ?? [],
    pagination: read && paging.paginationOf(read),
    isInitialLoading: !read && query.isFetching,
    isRefetching: !!read && query.isFetching,
    isError: query.isError,
    error: query.error,
    isEmpty: read?.total === 0,
    retry: () => void query.refetch(),
  };
}

export type SourcesPageBehavior = ReturnType<typeof useSourcesPage>;
