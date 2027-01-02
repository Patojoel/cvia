import { useState, type FormEvent } from "react";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useListPages } from "@/shared/hooks/usePaging";

import {
  readPostingSearch,
  type CatalogPosting,
} from "../../../models/CatalogPosting";
import {
  useGetCatalogOverviewQuery,
  useSearchCatalogPostingsQuery,
} from "../../api/catalogApi";

/** UC-119 R14 : retrouver une annonce signalée, puis la retirer. */
export function usePostingsPage() {
  const countryName = useCountryName();
  const overview = useGetCatalogOverviewQuery();
  const countries = overview.data?.countries ?? [];
  const [chosen, setChosen] = useState("");
  const [text, setText] = useState("");
  const [searched, setSearched] = useState<{
    countryCode: string;
    text: string;
  } | null>(null);
  const [removing, setRemoving] = useState<CatalogPosting | null>(null);
  const countryCode = chosen || (countries[0]?.countryCode ?? "");
  const query = useSearchCatalogPostingsQuery(
    searched ?? { countryCode: "", text: "" },
    { skip: !searched, refetchOnMountOrArgChange: true },
  );
  const written = readPostingSearch(text);
  const postings = query.isError ? undefined : query.currentData;
  const pages = useListPages(postings ?? []);

  return {
    countries: countries.map((country) => ({
      value: country.countryCode,
      label: countryName(country.countryCode),
    })),
    isLoading: overview.isLoading,
    overviewError: overview.isError ? overview.error : null,
    retryOverview: () => void overview.refetch(),

    countryCode,
    setCountryCode: setChosen,
    text,
    setText,
    canSearch: written !== null && countryCode !== "",
    search: (event: FormEvent) => {
      event.preventDefault();
      if (!written || !countryCode) return;
      setSearched({ countryCode, text: written });
      pages.pagination.onPage(1);
    },

    postings: postings && pages.items,
    pagination: pages.pagination,
    isSearching: !!searched && !postings && query.isFetching,
    isRefetching: !!postings && query.isFetching,
    searchError: searched && query.isError ? query.error : null,
    retrySearch: () => void query.refetch(),

    removing,
    askRemoval: setRemoving,
    closeRemoval: () => setRemoving(null),
  };
}

export type PostingsPageBehavior = ReturnType<typeof usePostingsPage>;
