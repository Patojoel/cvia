import { api, gatewayQuery } from "@/app/store/api";

import type { GetApiStatusResponse } from "../../usecases/get/GetApiStatusResponse";

export const statusApi = api.injectEndpoints({
  endpoints: (build) => ({
    getApiStatus: build.query<GetApiStatusResponse, void>({
      queryFn: gatewayQuery(({ system }, _arg, signal) =>
        system.status.statusReadGateway.getStatus(signal),
      ),
      providesTags: [{ type: "ApiStatus", id: "CURRENT" }],
    }),
  }),
});

export const { useGetApiStatusQuery } = statusApi;
