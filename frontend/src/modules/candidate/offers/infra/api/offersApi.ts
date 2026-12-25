import { api, gatewayQuery } from "@/app/store/api";

import type { JobOffer } from "../../models/JobOffer";

export const offersApi = api.injectEndpoints({
  endpoints: (build) => ({
    getMyJobOffer: build.query<JobOffer, string>({
      queryFn: gatewayQuery(({ candidate }, offerId, signal) =>
        candidate.offers.offersReadGateway.getMyJobOffer(offerId, signal),
      ),
      providesTags: (_result, _error, offerId) => [
        { type: "JobOffers", id: offerId },
      ],
    }),
  }),
});

export const { useGetMyJobOfferQuery } = offersApi;
