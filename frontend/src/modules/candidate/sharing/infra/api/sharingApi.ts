import { api, gatewayQuery } from "@/app/store/api";

import type { PublicLink } from "../../models/PublicLink";

export const sharingApi = api.injectEndpoints({
  endpoints: (build) => ({
    listMyPublicLinks: build.query<PublicLink[], void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.sharing.sharingReadGateway.listMyPublicLinks(signal),
      ),
      providesTags: [{ type: "PublicLinks", id: "LIST" }],
    }),
  }),
});

export const { useListMyPublicLinksQuery } = sharingApi;
