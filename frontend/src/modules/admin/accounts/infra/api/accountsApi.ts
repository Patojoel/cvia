import { api, gatewayQuery } from "@/app/store/api";

import type { AccountQuery } from "../../models/accountQuery";
import type { FoundAccount, SupportAccount } from "../../models/SupportAccount";

export const adminAccountsApi = api.injectEndpoints({
  endpoints: (build) => ({
    searchAccounts: build.query<FoundAccount[], AccountQuery>({
      queryFn: gatewayQuery(({ admin }, query, signal) =>
        admin.accounts.accountsReadGateway.searchAccounts(query, signal),
      ),
      // La saisie est une donnée personnelle : elle ne reste pas en mémoire.
      keepUnusedDataFor: 0,
    }),
    getSupportAccount: build.query<SupportAccount, string>({
      queryFn: gatewayQuery(({ admin }, userId, signal) =>
        admin.accounts.accountsReadGateway.openSupportAccount(userId, signal),
      ),
      providesTags: ["AdminAccounts"],
    }),
  }),
});

export const { useSearchAccountsQuery, useGetSupportAccountQuery } =
  adminAccountsApi;
