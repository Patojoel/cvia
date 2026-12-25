import { api, gatewayQuery } from "@/app/store/api";

import type { GetMyReferralResponse } from "../../usecases/get-my-referral/GetMyReferralResponse";

export const referralApi = api.injectEndpoints({
  endpoints: (build) => ({
    getMyReferral: build.query<GetMyReferralResponse, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.referral.referralReadGateway.getMyReferral(signal),
      ),
      providesTags: [{ type: "Referral", id: "MINE" }],
    }),
  }),
});

export const { useGetMyReferralQuery } = referralApi;
