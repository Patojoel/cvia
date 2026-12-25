import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { OpenFoundOfferCommand } from "./OpenFoundOfferCommand";
import type { OpenFoundOfferResponse } from "./OpenFoundOfferResponse";

export const openFoundOfferAsync = createAppAsyncThunk<
  OpenFoundOfferResponse,
  OpenFoundOfferCommand
>("jobSearches/openFoundOffer", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.jobSearches.jobSearchesWriteGateway.openFoundOffer(
        command,
      ),
    rejectWithValue,
  }),
);
