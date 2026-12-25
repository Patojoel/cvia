import { skipToken } from "@reduxjs/toolkit/query";
import { useLocation, useNavigate } from "react-router-dom";

import type { ErrorState } from "@/shared/errors/getErrorState";

import type { AccountQuery } from "../../../models/accountQuery";
import { useSearchAccountsQuery } from "../../api/accountsApi";
import { useAccountSearchForm } from "../components/useAccountSearchForm";

/** Ce que l'accueil transmet : jamais dans l'adresse (donnée personnelle). */
export interface AccountSearchState {
  query: AccountQuery;
  text: string;
}

/** UC-074 : la recherche exacte et son résultat (0 ou 1 compte). */
export function useAccountSearch() {
  const navigate = useNavigate();
  const location = useLocation();
  const state = location.state as AccountSearchState | null;
  const search = useSearchAccountsQuery(state?.query ?? skipToken);
  const form = useAccountSearchForm((query, text) => {
    // La même recherche relancée relit le compte.
    if (JSON.stringify(query) === JSON.stringify(state?.query))
      void search.refetch();
    else
      void navigate(location.pathname, {
        replace: true,
        state: { query, text } satisfies AccountSearchState,
      });
  }, state?.text);

  const accounts = search.isError ? undefined : search.currentData;

  return {
    form,
    accounts,
    hasSearched: !!state,
    isSearching: !!state && search.isFetching,
    isError: !!state && search.isError,
    error: search.error as ErrorState | undefined,
    retry: () => void search.refetch(),
  };
}

export type AccountSearchBehavior = ReturnType<typeof useAccountSearch>;
