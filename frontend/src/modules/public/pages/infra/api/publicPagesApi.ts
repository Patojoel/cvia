import { api, gatewayQuery } from "@/app/store/api";

import type { PublicPage } from "../../models/PublicPage";

export const publicPagesApi = api.injectEndpoints({
  endpoints: (build) => ({
    getPublicPage: build.query<PublicPage, string>({
      queryFn: gatewayQuery((dependencies, token, signal) =>
        dependencies.public.pages.publicPagesReadGateway.getPublicPage(
          token,
          signal,
        ),
      ),
    }),
  }),
});

export const { useGetPublicPageQuery } = publicPagesApi;
