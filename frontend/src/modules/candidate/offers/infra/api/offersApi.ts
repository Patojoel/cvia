import { api, gatewayQuery } from "@/app/store/api";

import type { JobOffer, JobOfferMatch } from "../../models/JobOffer";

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
    // UC-054 R2 : recalculé après une correction de la fiche ou un changement du CV global.
    getMyJobOfferMatch: build.query<JobOfferMatch, string>({
      queryFn: gatewayQuery(({ candidate }, offerId, signal) =>
        candidate.offers.offersReadGateway.getMyJobOfferMatch(offerId, signal),
      ),
      providesTags: (_result, _error, offerId) => [
        { type: "JobOfferMatches", id: offerId },
        { type: "GlobalCv", id: "MINE" },
      ],
    }),
  }),
});

export const { useGetMyJobOfferQuery, useGetMyJobOfferMatchQuery } = offersApi;
