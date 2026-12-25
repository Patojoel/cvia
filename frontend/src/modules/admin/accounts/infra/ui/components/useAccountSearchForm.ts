import { useState, type FormEvent } from "react";

import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";

import {
  parseAccountQuery,
  type AccountQuery,
  type AccountQueryIssue,
} from "../../../models/accountQuery";

/**
 * UC-074 : la saisie d'une recherche, à l'accueil et sur l'écran des comptes.
 * Un numéro sans « + » est lu avec le pays de l'admin.
 */
export function useAccountSearchForm(
  onSearch: (query: AccountQuery, text: string) => void,
  initial = "",
) {
  const { data: me } = useGetMeQuery();
  const [text, setText] = useState(initial);
  const [issue, setIssue] = useState<AccountQueryIssue | null>(null);

  return {
    text,
    issue,
    change: (value: string) => {
      setText(value);
      setIssue(null);
    },
    submit: (event: FormEvent) => {
      event.preventDefault();
      const result = parseAccountQuery(text, me?.countryCode ?? null);
      if ("issue" in result) setIssue(result.issue);
      else onSearch(result.query, text);
    },
  };
}

export type AccountSearchFormBehavior = ReturnType<typeof useAccountSearchForm>;
