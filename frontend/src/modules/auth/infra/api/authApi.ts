import { api, gatewayQuery } from "@/app/store/api";

import type { Country } from "../../models/Country";
import type { SessionUser } from "../../models/SessionUser";

export const authApi = api.injectEndpoints({
  endpoints: (build) => ({
    listCountries: build.query<Country[], void>({
      queryFn: gatewayQuery(({ auth }, _arg, signal) =>
        auth.authReadGateway.listCountries(signal),
      ),
      providesTags: [{ type: "Countries", id: "ACTIVE" }],
      // Donnée de référence : elle change rarement.
      keepUnusedDataFor: 3600,
    }),
    getMe: build.query<SessionUser, void>({
      queryFn: gatewayQuery(({ auth }, _arg, signal) =>
        auth.authReadGateway.getMe(signal),
      ),
      providesTags: [{ type: "Session", id: "ME" }],
    }),
  }),
});

export const { useListCountriesQuery, useGetMeQuery } = authApi;
