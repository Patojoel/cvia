import { api, gatewayQuery } from "@/app/store/api";

import type { Portfolio } from "../../models/Portfolio";
import type { ProjectDescription } from "../../models/ProjectDescription";

export const portfolioApi = api.injectEndpoints({
  endpoints: (build) => ({
    getMyPortfolio: build.query<Portfolio, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.portfolio.portfolioReadGateway.getMyPortfolio(signal),
      ),
      providesTags: [{ type: "Portfolio", id: "MINE" }],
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

export const { useGetMyPortfolioQuery, useGetMyProjectDescriptionQuery } =
  portfolioApi;
