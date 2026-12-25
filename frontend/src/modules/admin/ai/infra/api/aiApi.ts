import { api, gatewayQuery } from "@/app/store/api";

import type { AiCosts, AiCostsQuery } from "../../models/AiCosts";
import type { PromptFamily } from "../../models/PromptFamily";

export const adminAiApi = api.injectEndpoints({
  endpoints: (build) => ({
    getAiCosts: build.query<AiCosts, AiCostsQuery>({
      queryFn: gatewayQuery(({ admin }, query, signal) =>
        admin.ai.aiReadGateway.getAiCosts(query, signal),
      ),
    }),
    listPrompts: build.query<PromptFamily[], void>({
      queryFn: gatewayQuery(({ admin }, _arg, signal) =>
        admin.ai.aiReadGateway.listPrompts(signal),
      ),
      providesTags: ["AdminPrompts"],
    }),
  }),
});

export const { useGetAiCostsQuery, useListPromptsQuery } = adminAiApi;
