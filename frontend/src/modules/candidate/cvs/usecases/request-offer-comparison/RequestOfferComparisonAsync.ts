import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestOfferComparisonCommand } from "./RequestOfferComparisonCommand";
import type { RequestOfferComparisonResponse } from "./RequestOfferComparisonResponse";

/** UC-068 : gratuit ; rend la comparaison existante si rien n'a changé. */
export const requestOfferComparisonAsync = createAppAsyncThunk<
  RequestOfferComparisonResponse,
  RequestOfferComparisonCommand
>("cvs/requestOfferComparison", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.requestOfferComparison(
        command,
      ),
    rejectWithValue,
  }),
);
