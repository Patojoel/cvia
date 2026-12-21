import { api, gatewayQuery } from "@/app/store/api";

import type { GetMyCreditsResponse } from "../../usecases/get-my-credits/GetMyCreditsResponse";

export const creditsApi = api.injectEndpoints({
  endpoints: (build) => ({
    getMyCredits: build.query<GetMyCreditsResponse, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.credits.creditsReadGateway.getMyCredits(signal),
      ),
      providesTags: [{ type: "Credits", id: "MINE" }],
    }),
  }),
});

export const { useGetMyCreditsQuery } = creditsApi;
