import { api, gatewayQuery } from "@/app/store/api";

import type { PortfolioSite } from "../../models/PortfolioSite";

export const portfolioSiteApi = api.injectEndpoints({
  endpoints: (build) => ({
    getPortfolioSite: build.query<PortfolioSite, string>({
      queryFn: gatewayQuery((dependencies, address, signal) =>
        dependencies.public.portfolioSite.portfolioSiteReadGateway.getPortfolioSite(
          address,
          signal,
        ),
      ),
    }),
  }),
});

export const { useGetPortfolioSiteQuery } = portfolioSiteApi;
