import { useState } from "react";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { isoDay } from "@/modules/candidate/offers/models/JobOffer";
import { useListPages } from "@/shared/hooks/usePaging";
import { SHORT_PAGE_SIZES } from "@/shared/utils/pagination";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  daysAgo,
  NO_JOB_FOUND,
  type JobSearchSummary,
} from "../../../models/JobSearch";
import { useListMyJobSearchesQuery } from "../../api/jobSearchesApi";

/** R10 : les recherches des 60 derniers jours, à rouvrir. */
export function useRecentSearches() {
  // 1. Paramètres et outils
  const { formatMessage, formatRelativeTime } = useI18n();
  const countryName = useCountryName();

  // 2. Lectures
  const query = useListMyJobSearchesQuery(undefined, {
    refetchOnMountOrArgChange: true,
  });

  // 3. État local
  const [today] = useState(() => isoDay(new Date()));

  // 4. Valeurs dérivées
  const searches = query.isError ? [] : (query.data ?? []);
  const detail = (search: JobSearchSummary) => {
    if (search.status === "searching")
      return formatMessage({ id: "jobSearches.recent.searching" });
    if (search.status === "failed")
      return formatMessage({
        id:
          search.errorCode === NO_JOB_FOUND
            ? "jobSearches.recent.none"
            : "jobSearches.recent.failed",
      });
    const days = daysAgo(isoDay(new Date(search.requestedAt)), today) ?? 0;
    return formatMessage({
      id: "jobSearches.recent.ready",
      values: {
        count: search.offerCount,
        when: formatRelativeTime(-days, "day", { numeric: "auto" }),
      },
    });
  };
  const title = ({ job, town, countryCode }: JobSearchSummary) =>
    town
      ? formatMessage({
          id: "jobSearches.recent.title",
          values: { job, town },
        })
      : formatMessage({
          id: "jobSearches.recent.titleWide",
          values: {
            job,
            place: countryCode
              ? countryName(countryCode)
              : formatMessage({ id: "jobSearches.place.worldwideIn" }),
          },
        });
  const pages = useListPages(searches, {
    name: "searches",
    sizes: SHORT_PAGE_SIZES,
  });

  // 7. Contrat rendu à la vue
  return {
    isError: query.isError,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    rows: pages.items.map((search) => ({
      id: search.id,
      title: title(search),
      detail: search.isRemote
        ? formatMessage({
            id: "jobSearches.recent.remote",
            values: { detail: detail(search) },
          })
        : detail(search),
      href: candidatePaths.jobSearch(search.id),
    })),
    pagination: pages.pagination,
  };
}

export type RecentSearchesBehavior = ReturnType<typeof useRecentSearches>;
