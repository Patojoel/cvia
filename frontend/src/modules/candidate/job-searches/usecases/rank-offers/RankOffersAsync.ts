import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RankOffersCommand } from "./RankOffersCommand";

/** UC-121 R6 : les offres sont payées, pas leur tri. */
export const rankOffersAsync = createAppAsyncThunk<void, RankOffersCommand>(
  "jobSearches/rankOffers",
  (command, { extra, rejectWithValue }) =>
    apiMiddleware({
      apiCall:
        extra.candidate.jobSearches.jobSearchesWriteGateway.rankOffers(command),
      rejectWithValue,
    }),
);
