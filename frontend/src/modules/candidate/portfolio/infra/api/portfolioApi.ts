import { api, gatewayQuery } from "@/app/store/api";

import type { Portfolio } from "../../models/Portfolio";
import type { ProjectDescription } from "../../models/ProjectDescription";
import type { AddressCheck } from "../../models/siteAddress";

export const portfolioApi = api.injectEndpoints({
  endpoints: (build) => ({
    getMyPortfolio: build.query<Portfolio, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.portfolio.portfolioReadGateway.getMyPortfolio(signal),
      ),
      providesTags: [{ type: "Portfolio", id: "MINE" }],
    }),
    // Une adresse libre ne le reste pas : la réponse ne se garde pas longtemps.
    checkPortfolioAddress: build.query<AddressCheck, string>({
      queryFn: gatewayQuery(({ candidate }, address, signal) =>
        candidate.portfolio.portfolioReadGateway.checkAddress(address, signal),
      ),
      providesTags: [{ type: "PortfolioAddress", id: "CHECK" }],
      keepUnusedDataFor: 10,
    }),
    getMyProjectDescription: build.query<ProjectDescription, string>({
      queryFn: gatewayQuery(({ candidate }, id, signal) =>
        candidate.portfolio.portfolioReadGateway.getMyProjectDescription(
          id,
          signal,
        ),
      ),
    }),
  }),
});

export const {
  useGetMyPortfolioQuery,
  useCheckPortfolioAddressQuery,
  useGetMyProjectDescriptionQuery,
} = portfolioApi;
