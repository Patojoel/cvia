import { api, gatewayQuery } from "@/app/store/api";

import type { GetMyCreditPacksResponse } from "../../usecases/get-my-credit-packs/GetMyCreditPacksResponse";
import type { GetMyCreditsResponse } from "../../usecases/get-my-credits/GetMyCreditsResponse";

export const creditsApi = api.injectEndpoints({
  endpoints: (build) => ({
    getMyCredits: build.query<GetMyCreditsResponse, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.credits.creditsReadGateway.getMyCredits(signal),
      ),
      providesTags: [{ type: "Credits", id: "MINE" }],
    }),
    getMyCreditPacks: build.query<GetMyCreditPacksResponse, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.credits.creditsReadGateway.listMyCreditPacks(signal),
      ),
      providesTags: [{ type: "CreditPacks", id: "MINE" }],
      // Donnée de référence du pays : elle change rarement.
      keepUnusedDataFor: 3600,
    }),
  }),
});

export const { useGetMyCreditsQuery, useGetMyCreditPacksQuery } = creditsApi;
